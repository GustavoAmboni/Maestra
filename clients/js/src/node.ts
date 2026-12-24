import { connect } from 'node:net';
import { posix } from 'node:path';
import { createClient, type MaestraClient } from './client.js';
import { MaestraError } from './errors.js';
import { defaultMaxFrameBytes, encodeFrame, FrameDecoder } from './framing.js';
import type { Transport } from './transport.js';

const scheme = 'ipc://';

export function toPipePath(address: string, platform: string = process.platform): string {
  const name = address.startsWith(scheme) ? address.slice(scheme.length) : '';
  if (name.length === 0 || name.includes('/') || name.includes('\\')) {
    throw new Error(`Address '${address}' must look like ipc://<name>, with no slashes in the name.`);
  }
  return platform === 'win32' ? `\\\\.\\pipe\\${name}` : posix.join(process.env['TMPDIR'] || '/tmp', `CoreFxPipe_${name}`);
}

export function connectIpc(address: string, maxFrameBytes = defaultMaxFrameBytes): Promise<MaestraClient & { close(): void }> {
  const path = toPipePath(address);
  return new Promise((resolve, reject) => {
    const socket = connect(path);
    const decoder = new FrameDecoder(maxFrameBytes);
    let reason = 'Connection closed.';
    const handlers = new Set<(message: string) => void>();
    const pending = new Set<(error: unknown) => void>();
    socket.once('error', reject);
    socket.on('data', (chunk: Buffer) => {
      try {
        for (const message of decoder.push(chunk)) for (const handler of handlers) handler(message);
      } catch (error) {
        socket.destroy(error as Error);
      }
    });
    socket.on('close', () => {
      for (const fail of pending) fail(new MaestraError('disconnected', reason));
      pending.clear();
    });
    socket.once('connect', () => {
      socket.off('error', reject);
      socket.on('error', (error) => {
        reason = `Connection closed: ${error.message}`;
      });
      const transport: Transport = {
        send: (message) => {
          const frame = encodeFrame(message);
          if (frame.length - 4 > maxFrameBytes) throw new MaestraError('bad_request', 'Message too large.');
          socket.write(frame);
        },
        onMessage(handler) {
          handlers.add(handler);
          return () => handlers.delete(handler);
        },
      };
      const client = createClient(transport);
      resolve({
        play<T = unknown>(route: string, payload?: unknown): Promise<T> {
          return new Promise<T>((done, fail) => {
            if (socket.destroyed) {
              fail(new MaestraError('disconnected', reason));
              return;
            }
            pending.add(fail);
            client.play<T>(route, payload).then(
              (value) => {
                pending.delete(fail);
                done(value);
              },
              (error: unknown) => {
                pending.delete(fail);
                fail(error);
              },
            );
          });
        },
        on: client.on,
        close: () => socket.destroy(),
      });
    });
  });
}
