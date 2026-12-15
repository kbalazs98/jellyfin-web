import { beforeEach, describe, expect, it, vi } from 'vitest';

import {
    clearFamilyProfileSessions,
    getFamilyProfileSession,
    getFamilyProfileSessions,
    removeFamilyProfileSession,
    revokeFamilyProfileSession,
    revokeFamilyProfileSessions,
    setFamilyProfileSession
} from './familyProfileSessions';

describe('family profile sessions', () => {
    beforeEach(() => {
        localStorage.clear();
        clearFamilyProfileSessions();
    });

    it('persists tokens independently per server', () => {
        setFamilyProfileSession('server-a', 'token-a');
        setFamilyProfileSession('server-b', 'token-b');

        expect(getFamilyProfileSession('server-a')).toBe('token-a');
        expect(getFamilyProfileSession('server-b')).toBe('token-b');
        expect(JSON.parse(localStorage.getItem('jellyfin-family-profile-sessions') || '[]')).toEqual([
            { serverId: 'server-a', token: 'token-a' },
            { serverId: 'server-b', token: 'token-b' }
        ]);
    });

    it('restores a family session after the page module is reloaded', async () => {
        setFamilyProfileSession('server-a', 'token-a');
        vi.resetModules();
        const sessionStorage = await import('./familyProfileSessions');

        expect(sessionStorage.getFamilyProfileSession('server-a')).toBe('token-a');
    });

    it('removes only the requested server session', () => {
        setFamilyProfileSession('server-a', 'token-a');
        setFamilyProfileSession('server-b', 'token-b');

        removeFamilyProfileSession('server-a');

        expect(getFamilyProfileSession('server-a')).toBeUndefined();
        expect(getFamilyProfileSession('server-b')).toBe('token-b');
    });

    it('revokes the server token and clears local state even when the request fails', async () => {
        setFamilyProfileSession('server-a', 'token-a');
        const apiClient = { getUrl: vi.fn(() => 'https://jellyfin.test/FamilyProfiles/Logout') };
        vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new Error('offline')));

        await revokeFamilyProfileSession('server-a', apiClient);

        expect(fetch).toHaveBeenCalledWith('https://jellyfin.test/FamilyProfiles/Logout', expect.objectContaining({
            method: 'POST',
            body: JSON.stringify({ SessionToken: 'token-a' }),
            credentials: 'same-origin'
        }));
        expect(getFamilyProfileSession('server-a')).toBeUndefined();
        vi.unstubAllGlobals();
    });

    it('revokes every saved server session on full logout', async () => {
        setFamilyProfileSession('server-a', 'token-a');
        setFamilyProfileSession('server-b', 'token-b');
        vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: true }));

        await revokeFamilyProfileSessions((serverId: string) => ({
            getUrl: (path: string) => `https://${serverId}.test/${path}`
        }));

        expect(fetch).toHaveBeenCalledTimes(2);
        expect(getFamilyProfileSessions()).toEqual([]);
        vi.unstubAllGlobals();
    });
});
