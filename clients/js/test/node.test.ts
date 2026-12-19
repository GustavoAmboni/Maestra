import { createServer, type Server, type Socket } from 'node:net';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { randomUUID } from 'node:crypto';
import { afterEach, describe, expect, it } from 'vitest';
import { encodeFrame, FrameDecoder } from '../src/framing.js';
import { connectIpc, toPipePath } from '../src/node.js';

let server: Server | undefined;

afterEach(async () => {
  await new Promise<void>((done) => (server ? server.close(() => done()) : done()));
  server = undefined;
});

function listen(onSocket: (socket: Socket) => void): Promise<string> {
  const address = `ipc://maestro-js-${randomUUID().replaceAll('-', '')}`;
  return new Promise((resolve) => {
    server = createServer(onSocket);
    server.listen(toPipePath(address), () => resolve(address));
  });
}

describe('toPipePath', () => {
  it('maps to a Windows named pipe', () => {
    expect(toPipePath('ipc://x', 'win32')).toBe('\\\\.\\pipe\\x');
  });

  it('maps to the .NET Unix socket path', () => {
    expect(toPipePath('ipc://x', 'linux')).toBe(join(tmpdir(), 'CoreFxPipe_x'));
  });

  it.each(['http://x', 'ipc://', 'ipc://a/b', 'ipc://a\\b'])('rejects %s', (address) => {
    expect(() => toPipePath(address)).toThrow();
  });
});

describe('connectIpc', () => {
  it('round-trips a call', async () => {
    const address = await listen((socket) => {
      const decoder = new FrameDecoder();
      socket.on('data', (chunk: Buffer) => {
        for (const message of decoder.push(chunk)) {
          const request = JSON.parse(message) as { id: number; route: string };
          socket.write(encodeFrame(JSON.stringify({ id: request.id, ok: true, data: request.route })));
        }
      });
    });
    const client = await connectIpc(address);

    await expect(client.play('fetch/users')).resolves.toBe('fetch/users');
    client.close();
  });

  it('rejects pending calls when the connection closes', async () => {
    const address = await listen((socket) => {
      socket.on('data', () => socket.destroy());
    });
    const client = await connectIpc(address);

    await expect(client.play('fetch/users')).rejects.toMatchObject({ code: 'disconnected' });
  });
});
