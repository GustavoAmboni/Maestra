import { describe, expect, it } from 'vitest';
import { createClient, MaestroError } from '../src/index.js';
import { FakeTransport } from './fakeTransport.js';

describe('createClient', () => {
  it('sends the route and resolves with the data', async () => {
    const transport = new FakeTransport();
    const client = createClient(transport);

    const user = client.play<{ id: number }>('fetch/user/42');
    transport.deliver('{"id":1,"ok":true,"data":{"id":42}}');

    expect(transport.sent).toEqual(['{"id":1,"route":"fetch/user/42"}']);
    await expect(user).resolves.toEqual({ id: 42 });
  });

  it('sends the payload when one is given', () => {
    const transport = new FakeTransport();

    void createClient(transport).play('update/user/42', { name: 'Ana', email: 'ana@example.com' });

    expect(transport.sent).toEqual(['{"id":1,"route":"update/user/42","payload":{"name":"Ana","email":"ana@example.com"}}']);
  });

  it('sends an explicit null payload', () => {
    const transport = new FakeTransport();

    void createClient(transport).play('x', null);

    expect(transport.sent).toEqual(['{"id":1,"route":"x","payload":null}']);
  });

  it('matches responses to calls by id', async () => {
    const transport = new FakeTransport();
    const client = createClient(transport);

    const first = client.play('a');
    const second = client.play('b');
    transport.deliver('{"id":2,"ok":true,"data":"second"}');
    transport.deliver('{"id":1,"ok":true,"data":"first"}');

    await expect(first).resolves.toBe('first');
    await expect(second).resolves.toBe('second');
  });

  it('rejects with a MaestroError on an error response', async () => {
    const transport = new FakeTransport();
    const call = createClient(transport).play('nope');

    transport.deliver('{"id":1,"ok":false,"error":{"code":"not_found","message":"No cue matches route \'nope\'."}}');

    const error = await call.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(MaestroError);
    expect(error).toMatchObject({ code: 'not_found', message: "No cue matches route 'nope'." });
  });

  it('ignores messages it cannot match', async () => {
    const transport = new FakeTransport();
    const call = createClient(transport).play('a');

    transport.deliver('garbage');
    transport.deliver('{"id":99,"ok":true,"data":1}');
    transport.deliver('{"id":null,"ok":false,"error":{"code":"bad_request","message":"m"}}');
    transport.deliver('{"id":1,"ok":true,"data":"late"}');

    await expect(call).resolves.toBe('late');
  });
});
