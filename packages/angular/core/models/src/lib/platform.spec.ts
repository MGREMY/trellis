import { BffUserSchema, NotificationEnvelopeSchema } from './platform';

describe('BffUserSchema', () => {
  it('keeps the null values of the API', () => {
    const user = { sub: '1', name: null, email: null, logoutUrl: '/bff/logout?sid=1' };

    expect(BffUserSchema.parse(user)).toEqual(user);
  });

  it('rejects a missing field', () => {
    expect(BffUserSchema.safeParse({ sub: '1', name: null, email: null }).success).toBe(false);
  });
});

describe('NotificationEnvelopeSchema', () => {
  it('decodes the creation date and leaves the payload as it is', () => {
    const envelope = NotificationEnvelopeSchema.parse({
      id: '0199f0a0-0000-7000-8000-000000000001',
      module: 'roles',
      type: 'role-assigned',
      payload: { roleId: '1' },
      createdAt: '2026-12-06T10:00:00+00:00',
      persistent: true,
    });

    expect(envelope.createdAt).toEqual(new Date('2026-12-06T10:00:00Z'));
    expect(envelope.payload).toEqual({ roleId: '1' });
  });
});
