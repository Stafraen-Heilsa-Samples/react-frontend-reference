import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import {
  AUTH_FAILED_URL,
  clearAuthRecoveryMarker,
  nextRecoveryAction,
  recoverFromUnauthenticated,
  resetAuthRecoveryForTests,
} from '@/api/authRecovery';

describe('nextRecoveryAction', () => {
  it('AlreadyRecovering_Ignores', () => {
    expect(nextRecoveryAction({ isRecovering: true, lastAttemptAt: 0, now: 100_000 })).toBe(
      'ignore',
    );
  });

  it('NoRecentAttempt_Reloads', () => {
    expect(nextRecoveryAction({ isRecovering: false, lastAttemptAt: 0, now: 100_000 })).toBe(
      'reload',
    );
  });

  it('RecentAttempt_GoesToTerminalNotice', () => {
    expect(nextRecoveryAction({ isRecovering: false, lastAttemptAt: 90_000, now: 100_000 })).toBe(
      'terminal',
    );
  });
});

describe('recoverFromUnauthenticated', () => {
  const reload = vi.fn();
  const assign = vi.fn();

  beforeEach(() => {
    resetAuthRecoveryForTests();
    sessionStorage.clear();
    reload.mockReset();
    assign.mockReset();
    vi.stubGlobal('location', { origin: 'http://localhost', reload, assign });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('FirstAndSecond401InSamePage_ReloadsOnce', () => {
    recoverFromUnauthenticated();
    recoverFromUnauthenticated();

    expect(reload).toHaveBeenCalledTimes(1);
    expect(assign).not.toHaveBeenCalled();
  });

  it('401RightAfterAReload_ShowsTheNoticeInsteadOfReloadingAgain', () => {
    sessionStorage.setItem('auth.reloadAt', String(Date.now()));

    recoverFromUnauthenticated();

    expect(assign).toHaveBeenCalledWith(AUTH_FAILED_URL);
    expect(reload).not.toHaveBeenCalled();
  });

  it('ClearMarker_AfterSuccessfulSession_AllowsAFreshReload', () => {
    sessionStorage.setItem('auth.reloadAt', String(Date.now()));
    clearAuthRecoveryMarker();

    recoverFromUnauthenticated();

    expect(reload).toHaveBeenCalledTimes(1);
  });
});
