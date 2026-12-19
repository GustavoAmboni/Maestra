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

describe('maestro', () => {
  it('rejects with no_transport when there is no host', async () => {
    const { maestro } = await import('../src/index.js');

    await expect(maestro.play('fetch/users')).rejects.toMatchObject({ code: 'no_transport', message: 'No Maestro host found.' });
  });

  it('finds a host installed after import', async () => {
    const { maestro } = await import('../src/index.js');
    const host = installHost();

    const call = maestro.play('fetch/user/42');
    host.push('{"id":1,"ok":true,"data":{"id":42}}');

    expect(host.sent).toEqual(['{"id":1,"route":"fetch/user/42"}']);
    await expect(call).resolves.toEqual({ id: 42 });
  });
});
