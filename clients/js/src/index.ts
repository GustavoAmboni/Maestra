import { createClient, type MaestraClient } from './client.js';
import { MaestraError } from './errors.js';
import { photinoTransport } from './photino.js';

export type { WireRequest, WireResponse } from './wire.js';
export type { Transport } from './transport.js';
export { createClient, type MaestraClient } from './client.js';
export { MaestraError } from './errors.js';
export { photinoTransport } from './photino.js';

let host: MaestraClient | undefined;

export const maestra: MaestraClient = {
  play<T = unknown>(route: string, payload?: unknown): Promise<T> {
    if (host === undefined) {
      const transport = photinoTransport();
      if (transport === undefined) return Promise.reject(new MaestraError('no_transport', 'No Maestra host found.'));
      host = createClient(transport);
    }
    return host.play<T>(route, payload);
  },
};
