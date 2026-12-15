import { beforeEach, describe, expect, it, vi } from 'vitest';

const mocks = vi.hoisted(() => ({
    logout: vi.fn(),
    currentApiClient: vi.fn(),
    clear: vi.fn(),
    reset: vi.fn(),
    show: vi.fn(),
    getFamilyProfileSession: vi.fn(),
    revokeFamilyProfileSessions: vi.fn()
}));

vi.mock('components/apphost', () => ({ appHost: { supports: vi.fn() } }));
vi.mock('components/viewContainer', () => ({ default: { reset: mocks.reset } }));
vi.mock('lib/jellyfin-apiclient', () => ({ ServerConnections: {
    logout: mocks.logout,
    currentApiClient: mocks.currentApiClient
} }));
vi.mock('../components/router/appRouter', () => ({ appRouter: { show: mocks.show } }));
vi.mock('./query/queryClient', () => ({ queryClient: { clear: mocks.clear } }));
vi.mock('./familyProfileSessions', () => ({
    getFamilyProfileSession: mocks.getFamilyProfileSession,
    revokeFamilyProfileSessions: mocks.revokeFamilyProfileSessions
}));
vi.mock('../components/toast/toast', () => ({ default: vi.fn() }));
vi.mock('../components/loading/loading', () => ({ default: {} }));
vi.mock('../components/alert', () => ({ default: vi.fn() }));
vi.mock('../components/confirm/confirm', () => ({ default: vi.fn() }));
vi.mock('../lib/globalize', () => ({ default: {} }));
vi.mock('../scripts/settings/webSettings', () => ({}));
vi.mock('../scripts/datetime', () => ({ default: {} }));
vi.mock('../components/backdrop/backdrop', () => ({ setBackdropTransparency: vi.fn() }));
vi.mock('../components/directorybrowser/directorybrowser', () => ({ default: {} }));
vi.mock('../components/dialogHelper/dialogHelper', () => ({ default: {} }));
vi.mock('../components/itemidentifier/itemidentifier', () => ({ default: {} }));

import { switchFamilyProfile } from './dashboard';

describe('switchFamilyProfile', () => {
    beforeEach(() => {
        vi.clearAllMocks();
        mocks.logout.mockResolvedValue(undefined);
        mocks.currentApiClient.mockReturnValue({ serverId: () => 'server id' });
        mocks.getFamilyProfileSession.mockReturnValue('family-session-token');
        mocks.revokeFamilyProfileSessions.mockResolvedValue(undefined);
    });

    it('logs out and clears user state before opening family login on the same server', async () => {
        await switchFamilyProfile();

        expect(mocks.logout).toHaveBeenCalledOnce();
        expect(mocks.clear).toHaveBeenCalledOnce();
        expect(mocks.reset).toHaveBeenCalledOnce();
        expect(mocks.show).toHaveBeenCalledWith('login?family=1&serverid=server%20id&resume=1');
        expect(mocks.revokeFamilyProfileSessions).not.toHaveBeenCalled();
        expect(mocks.logout.mock.invocationCallOrder[0]).toBeLessThan(mocks.clear.mock.invocationCallOrder[0]);
        expect(mocks.clear.mock.invocationCallOrder[0]).toBeLessThan(mocks.show.mock.invocationCallOrder[0]);
        expect(mocks.reset.mock.invocationCallOrder[0]).toBeLessThan(mocks.show.mock.invocationCallOrder[0]);
    });

    it('does not navigate if logout fails', async () => {
        mocks.logout.mockRejectedValue(new Error('logout failed'));

        await expect(switchFamilyProfile()).rejects.toThrow('logout failed');
        expect(mocks.clear).not.toHaveBeenCalled();
        expect(mocks.reset).not.toHaveBeenCalled();
        expect(mocks.show).not.toHaveBeenCalled();
    });

    it('revokes stored family sessions on full logout', async () => {
        const { logout } = await import('./dashboard');

        await logout();

        expect(mocks.revokeFamilyProfileSessions).toHaveBeenCalledWith(expect.any(Function));
        expect(mocks.show).toHaveBeenCalledWith('login');
    });
});
