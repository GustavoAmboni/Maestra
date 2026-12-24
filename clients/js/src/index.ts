import { createClient, type MaestroClient } from './client.js';
import { MaestroError } from './errors.js';
import { photinoTransport } from './photino.js';

export type { WireRequest, WireResponse } from './wire.js';
export type { Transport } from './transport.js';
export { createClient, type MaestroClient } from './client.js';
export { MaestroError } from './errors.js';
export { photinoTransport } from './photino.js';

let host: MaestroClient | undefined;

export const maestro: MaestroClient = {
  play<T = unknown>(route: string, payload?: unknown): Promise<T> {
    if (host === undefined) {
      const transport = photinoTransport();
      if (transport === undefined) return Promise.reject(new MaestroError('no_transport', 'No Maestro host found.'));
      host = createClient(transport);
    }
    return host.play<T>(route, payload);
  },
};
