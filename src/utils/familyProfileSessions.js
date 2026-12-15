const STORAGE_KEY = 'jellyfin-family-profile-sessions';
const memorySessions = new Map();

function readStoredSessions() {
    try {
        const sessions = JSON.parse(localStorage.getItem(STORAGE_KEY) || '[]');
        return Array.isArray(sessions) ? sessions.filter(session =>
            session && typeof session.serverId === 'string' && typeof session.token === 'string'
        ) : [];
    } catch {
        return [];
    }
}

function writeStoredSessions(sessions) {
    try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(sessions));
    } catch {
        // Keep the session usable for the lifetime of this page if storage is unavailable.
    }
}

export function getFamilyProfileSession(serverId) {
    if (!serverId) {
        return undefined;
    }

    return memorySessions.get(serverId) || readStoredSessions().find(session => session.serverId === serverId)?.token;
}

export function getFamilyProfileSessions() {
    const sessions = new Map(readStoredSessions().map(({ serverId, token }) => [ serverId, token ]));

    for (const [ serverId, token ] of memorySessions) {
        sessions.set(serverId, token);
    }

    return Array.from(sessions, ([ serverId, token ]) => ({ serverId, token }));
}

export function setFamilyProfileSession(serverId, token) {
    if (!serverId || !token) {
        return;
    }

    memorySessions.set(serverId, token);
    const sessions = getFamilyProfileSessions().filter(session => session.serverId !== serverId);
    sessions.push({ serverId, token });
    writeStoredSessions(sessions);
}

export function removeFamilyProfileSession(serverId, expectedToken) {
    if (!serverId) {
        return;
    }

    const currentToken = getFamilyProfileSession(serverId);
    if (expectedToken && currentToken !== expectedToken) {
        return;
    }

    memorySessions.delete(serverId);
    writeStoredSessions(readStoredSessions().filter(session => session.serverId !== serverId));
}

export function clearFamilyProfileSessions() {
    memorySessions.clear();
    writeStoredSessions([]);
}

export async function revokeFamilyProfileSession(serverId, apiClient, token = getFamilyProfileSession(serverId)) {
    if (!serverId || !token) {
        return;
    }

    try {
        if (apiClient) {
            await fetch(apiClient.getUrl('FamilyProfiles/Logout'), {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({ SessionToken: token }),
                credentials: 'same-origin'
            });
        }
    } catch {
        // Local logout must still complete when the server cannot be reached.
    } finally {
        removeFamilyProfileSession(serverId, token);
    }
}

export async function revokeFamilyProfileSessions(getApiClient) {
    const sessions = getFamilyProfileSessions();

    await Promise.allSettled(sessions.map(({ serverId, token }) =>
        revokeFamilyProfileSession(serverId, getApiClient(serverId), token)
    ));

    clearFamilyProfileSessions();
}
