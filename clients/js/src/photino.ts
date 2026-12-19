import type { Transport } from './transport.js';

type PhotinoExternal = {
  sendMessage(message: string): void;
  receiveMessage(callback: (message: string) => void): void;
};

export function photinoTransport(): Transport | undefined {
  const external = (globalThis as { window?: { external?: Partial<PhotinoExternal> } }).window?.external;
  if (typeof external?.sendMessage !== 'function' || typeof external.receiveMessage !== 'function') return undefined;
  const host = external as PhotinoExternal;
  const handlers = new Set<(message: string) => void>();
  host.receiveMessage((message) => {
    for (const handler of handlers) handler(message);
  });
  return {
    send: (message) => host.sendMessage(message),
    onMessage(handler) {
      handlers.add(handler);
      return () => handlers.delete(handler);
    },
  };
}
