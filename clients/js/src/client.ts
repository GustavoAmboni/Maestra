import { MaestraError } from './errors.js';
import type { Transport } from './transport.js';
import type { WireRequest, WireResponse } from './wire.js';

export interface MaestraClient {
  play<T = unknown>(route: string, payload?: unknown): Promise<T>;
}

type Pending = { resolve: (value: unknown) => void; reject: (error: unknown) => void };

export function createClient(transport: Transport): MaestraClient {
  let nextId = Math.floor(Math.random() * 2 ** 40);
  const pending = new Map<number, Pending>();

  transport.onMessage((message) => {
    let response: WireResponse;
    try {
      response = JSON.parse(message) as WireResponse;
    } catch {
      return;
    }
    if (typeof response?.id !== 'number' || typeof response.ok !== 'boolean') return;
    const call = pending.get(response.id);
    if (call === undefined) return;
    pending.delete(response.id);
    if (response.ok) call.resolve(response.data);
    else call.reject(new MaestraError(response.error.code, response.error.message));
  });

  return {
    play<T = unknown>(route: string, payload?: unknown): Promise<T> {
      const id = nextId++;
      const request: WireRequest = payload === undefined ? { id, route } : { id, route, payload };
      return new Promise<T>((resolve, reject) => {
        pending.set(id, { resolve: resolve as (value: unknown) => void, reject });
        try {
          transport.send(JSON.stringify(request));
        } catch (error) {
          pending.delete(id);
          reject(error);
        }
      });
    },
  };
}
