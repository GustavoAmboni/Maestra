import { MaestraError } from './errors.js';
import type { Transport } from './transport.js';
import type { WireEvent, WireRequest, WireResponse } from './wire.js';

export interface MaestraClient {
  play<T = unknown>(route: string, payload?: unknown): Promise<T>;
  on<T = unknown>(event: string, handler: (data: T) => void): () => void;
}

type Pending = { resolve: (value: unknown) => void; reject: (error: unknown) => void };

function isEvent(message: WireResponse | WireEvent): message is WireEvent {
  return typeof (message as WireEvent | null)?.event === 'string';
}

export function createClient(transport: Transport): MaestraClient {
  let nextId = Math.floor(Math.random() * 2 ** 40);
  const pending = new Map<number, Pending>();
  const listeners = new Map<string, Set<(data: unknown) => void>>();

  function deliver({ event, data }: WireEvent): void {
    let failure: { error: unknown } | undefined;
    for (const listener of [...(listeners.get(event) ?? [])]) {
      try {
        listener(data);
      } catch (error) {
        failure ??= { error };
      }
    }
    if (failure !== undefined) throw failure.error;
  }

  transport.onMessage((message) => {
    let response: WireResponse | WireEvent;
    try {
      response = JSON.parse(message) as WireResponse | WireEvent;
    } catch {
      return;
    }
    if (isEvent(response)) {
      deliver(response);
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
    on<T = unknown>(event: string, handler: (data: T) => void): () => void {
      const listener = (data: unknown): void => handler(data as T);
      const registered = listeners.get(event) ?? new Set();
      listeners.set(event, registered.add(listener));
      return () => {
        registered.delete(listener);
      };
    },
  };
}
