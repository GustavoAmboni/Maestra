import { describe, expect, it } from 'vitest';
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

  it('rejects oversized frames', () => {
    expect(() => new FrameDecoder(16).push(encodeFrame('x'.repeat(17)))).toThrow(RangeError);
  });
});
