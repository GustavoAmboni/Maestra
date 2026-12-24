import { afterEach, describe, expect, it, vi } from 'vitest';

type Stub = { sendMessage: (message: string) => void; receiveMessage: (callback: (message: string) => void) => void };

function installHost(): { sent: string[]; push: (message: string) => void } {
  const sent: string[] = [];
  let callback: ((message: string) => void) | undefined;
  const external: Stub = {
    sendMessage: (message) => sent.push(message),
    receiveMessage: (cb) => {
      callback = cb;
    },
  };
  (globalThis as { window?: unknown }).window = { external };
  return { sent, push: (message) => callback?.(message) };
}

afterEach(() => {
  delete (globalThis as { window?: unknown }).window;
  vi.resetModules();
});

describe('photinoTransport', () => {
  it('is undefined without a Photino host', async () => {
    const { photinoTransport } = await import('../src/index.js');

    expect(photinoTransport()).toBeUndefined();
  });

  it('sends and receives through window.external', async () => {
    const host = installHost();
    const { photinoTransport } = await import('../src/index.js');
    const transport = photinoTransport()!;
    const received: string[] = [];
    transport.onMessage((message) => received.push(message));

    transport.send('out');
    host.push('in');

    expect(host.sent).toEqual(['out']);
    expect(received).toEqual(['in']);
  });
});

describe('maestra', () => {
  it('rejects with no_transport when there is no host', async () => {
    const { maestra } = await import('../src/index.js');

    await expect(maestra.play('fetch/users')).rejects.toMatchObject({ code: 'no_transport', message: 'No Maestra host found.' });
  });

  it('finds a host installed after import', async () => {
    const { maestra } = await import('../src/index.js');
    const host = installHost();

    const call = maestra.play('fetch/user/42');
    const request = JSON.parse(host.sent[0]!) as { id: number; route: string };
    host.push(JSON.stringify({ id: request.id, ok: true, data: { id: 42 } }));

    expect(request.route).toBe('fetch/user/42');
    await expect(call).resolves.toEqual({ id: 42 });
  });

  it('cannot listen when there is no host', async () => {
    const { maestra } = await import('../src/index.js');

    expect(() => maestra.on('n', () => undefined)).toThrow('No Maestra host found.');
  });

  it('receives events from the host', async () => {
    const host = installHost();
    const { maestra } = await import('../src/index.js');
    const handler = vi.fn();
    maestra.on('n', handler);

    host.push('{"event":"n","data":1}');

    expect(handler).toHaveBeenCalledWith(1);
  });
});
