import { connect } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createClient, type MaestroClient } from './client.js';
import { MaestroError } from './errors.js';
import { encodeFrame, FrameDecoder } from './framing.js';
import type { Transport } from './transport.js';

const scheme = 'ipc://';

export function toPipePath(address: string, platform: NodeJS.Platform = process.platform): string {
  const name = address.startsWith(scheme) ? address.slice(scheme.length) : '';
  if (name.length === 0 || name.includes('/') || name.includes('\\')) {
    throw new Error(`Address '${address}' must look like ipc://<name>, with no slashes in the name.`);
  }
  return platform === 'win32' ? `\\\\.\\pipe\\${name}` : join(tmpdir(), `CoreFxPipe_${name}`);
}

export function connectIpc(address: string): Promise<MaestroClient & { close(): void }> {
  const path = toPipePath(address);
  return new Promise((resolve, reject) => {
    const socket = connect(path);
    const decoder = new FrameDecoder();
    const handlers = new Set<(message: string) => void>();
    const pending = new Set<(error: unknown) => void>();
    socket.once('error', reject);
    socket.on('data', (chunk: Buffer) => {
      for (const message of decoder.push(chunk)) for (const handler of handlers) handler(message);
    });
    socket.on('close', () => {
      for (const fail of pending) fail(new MaestroError('disconnected', 'Connection closed.'));
      pending.clear();
    });
    socket.once('connect', () => {
      socket.off('error', reject);
      socket.on('error', () => undefined);
      const transport: Transport = {
        send: (message) => {
          socket.write(encodeFrame(message));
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
              fail(new MaestroError('disconnected', 'Connection closed.'));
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
        close: () => socket.destroy(),
      });
    });
  });
}
