import { describe, expect, it, vi } from 'vitest';
import { encodeFrame, FrameDecoder } from '../src/framing.js';

describe('framing', () => {
  it('prefixes a little-endian length', () => {
    expect(Array.from(encodeFrame('hi'))).toEqual([2, 0, 0, 0, 104, 105]);
  });

  it('decodes frames fed one byte at a time', () => {
    const bytes = [...encodeFrame('one'), ...encodeFrame(''), ...encodeFrame('três')];
    const decoder = new FrameDecoder();
    const messages: string[] = [];

    for (const byte of bytes) messages.push(...decoder.push(Uint8Array.of(byte)));

    expect(messages).toEqual(['one', '', 'três']);
  });

  it('decodes a large frame followed by a small one', () => {
    const large = 'x'.repeat(300_000);
    const bytes = new Uint8Array([...encodeFrame(large), ...encodeFrame('next')]);
    const decoder = new FrameDecoder();
    const messages: string[] = [];

    for (let i = 0; i < bytes.length; i += 1000) messages.push(...decoder.push(bytes.subarray(i, i + 1000)));

    expect(messages).toEqual([large, 'next']);
  });

  it('joins the chunks of a frame once', () => {
    const frame = encodeFrame('x'.repeat(100_000));
    const decoder = new FrameDecoder();
    const set = vi.spyOn(Uint8Array.prototype, 'set');

    for (let i = 0; i < frame.length; i += 100) decoder.push(frame.subarray(i, i + 100));
    const copied = set.mock.calls.reduce((total, [source]) => total + source.length, 0);
    set.mockRestore();

    expect(copied).toBeLessThan(frame.length * 2);
  });

  it('rejects oversized frames', () => {
    expect(() => new FrameDecoder(16).push(encodeFrame('x'.repeat(17)))).toThrow(RangeError);
  });
});
