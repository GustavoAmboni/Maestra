export type WireRequest = { id: number; route: string; payload?: unknown };

export type WireEvent = { event: string; data: unknown };

export type WireResponse =
  | { id: number | null; ok: true; data: unknown }
  | { id: number | null; ok: false; error: { code: string; message: string } };
