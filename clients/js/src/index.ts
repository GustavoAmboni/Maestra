import { createClient, type MaestraClient } from './client.js';
import { MaestraError } from './errors.js';
import { photinoTransport } from './photino.js';

export type { WireEvent, WireRequest, WireResponse } from './wire.js';
export type { Transport } from './transport.js';
export { createClient, type MaestraClient } from './client.js';
export { MaestraError } from './errors.js';
export { photinoTransport } from './photino.js';

let host: MaestraClient | undefined;

function connect(): MaestraClient {
  if (host === undefined) {
    const transport = photinoTransport();
    if (transport === undefined) throw new MaestraError('no_transport', 'No Maestra host found.');
    host = createClient(transport);
  }
  return host;
}

export const maestra: MaestraClient = {
  async play<T = unknown>(route: string, payload?: unknown): Promise<T> {
    return connect().play<T>(route, payload);
  },
  on<T = unknown>(event: string, handler: (data: T) => void): () => void {
    return connect().on(event, handler);
  },
};
