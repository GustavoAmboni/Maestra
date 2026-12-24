import { createServer, type Server, type Socket } from 'node:net';
import { randomUUID } from 'node:crypto';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { encodeFrame, FrameDecoder } from '../src/framing.js';
import { connectIpc, toPipePath } from '../src/node.js';

let server: Server | undefined;

afterEach(async () => {
  vi.unstubAllEnvs();
  await new Promise<void>((done) => (server ? server.close(() => done()) : done()));
  server = undefined;
});

function listen(onSocket: (socket: Socket) => void): Promise<string> {
  const address = `ipc://maestra-js-${randomUUID().replaceAll('-', '')}`;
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
    vi.stubEnv('TMP', '/ignored');
    vi.stubEnv('TMPDIR', '');
    expect(toPipePath('ipc://x', 'linux')).toBe('/tmp/CoreFxPipe_x');

    vi.stubEnv('TMPDIR', '/var/t/');
    expect(toPipePath('ipc://x', 'linux')).toBe('/var/t/CoreFxPipe_x');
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

  it('rejects pending calls when a response is too large', async () => {
    const address = await listen((socket) => {
      socket.on('error', () => undefined);
      socket.on('data', () => socket.write(encodeFrame('x'.repeat(200))));
    });
    const client = await connectIpc(address, 100);

    await expect(client.play('fetch/users')).rejects.toMatchObject({
      code: 'disconnected',
      message: expect.stringContaining('200 bytes'),
    });
  });

  it('rejects only the call whose request is too large', async () => {
    const address = await listen((socket) => {
      const decoder = new FrameDecoder();
      socket.on('data', (chunk: Buffer) => {
        for (const message of decoder.push(chunk)) {
          const { id } = JSON.parse(message) as { id: number };
          socket.write(encodeFrame(JSON.stringify({ id, ok: true, data: 'small' })));
        }
      });
    });
    const client = await connectIpc(address, 100);

    const large = client.play('save', 'x'.repeat(200));
    const small = client.play('fetch/users');

    await expect(large).rejects.toMatchObject({ code: 'bad_request', message: 'Message too large.' });
    await expect(small).resolves.toBe('small');
    client.close();
  });

  it('rejects pending calls when the connection closes', async () => {
    const address = await listen((socket) => {
      socket.on('data', () => socket.destroy());
    });
    const client = await connectIpc(address);

    await expect(client.play('fetch/users')).rejects.toMatchObject({ code: 'disconnected' });
  });

  it('passes events through', async () => {
    const address = await listen((socket) => {
      socket.on('data', () => socket.write(encodeFrame('{"event":"n","data":1}')));
    });
    const client = await connectIpc(address);
    const event = new Promise((resolve) => client.on('n', resolve));

    client.play('start').catch(() => undefined);

    await expect(event).resolves.toBe(1);
    client.close();
  });
});
