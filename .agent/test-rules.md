# Test Rules — React Thin Client

> **Source:** Technology Policy for Digital Solutions, 1st edition, April 2026
> **Core principle:** Automated tests are part of every delivery. Home-built test frameworks are prohibited.

---

## 1. Coverage Requirements — Binding

| Metric | Requirement | Classification |
|--------|-------------|----------------|
| Coverage on new code (per release) | >= 80% | **MUST** |
| Total coverage | >= 65% | **MUST** |
| Total coverage between releases | Must never decrease | **MUST** |
| Automated tests in CI | Part of every quality gate | **MUST** |
| Quality gate halts on failure | Release is blocked | **MUST** |

---

## 2. Test Frameworks

| Type | Permitted tools | Notes |
|------|-----------------|-------|
| Unit tests | Vitest, Jest, or equivalent | Recognized frameworks only |
| Component tests | React Testing Library | Test behavior, not implementation |
| Accessibility tests | axe-core, jest-axe | Automated in CI |
| End-to-end (E2E) | Playwright, Cypress | For integration and acceptance tests |
| Home-built frameworks | **PROHIBITED** | Banned per technology policy |

---

## 3. Test Types

### 3.1 Unit Tests

Test individual units in isolation — hooks, utility functions, components.

**What to test:**

- Custom hooks — correct API calls, correct states
- Utility functions (formatters, validators, etc.)
- Components — correct rendering given different props
- Loading, success, and error states
- Edge cases: empty data, null, undefined

**What NOT to test:**

- Implementation details (internal state changes, private methods)
- Third-party libraries themselves (React, router, etc.)
- CSS/style changes (unless accessibility-related)

### 3.2 Component Tests

Test components as the user experiences them — not internal implementation.

**Rules:**

- Use `screen.getByRole()`, `getByLabelText()`, `getByText()` — never `getByTestId()` unless as a last resort
- Test user interactions: click, type, tab, enter
- Mock API calls, not components

### 3.3 Accessibility Tests

**Automated in CI — MUST be part of the quality gate.**

| Item | Requirement |
|------|-------------|
| axe-core in CI | Run on all pages/components — quality gate halts on violation |
| Screen reader (manual) | Tested before every release (NVDA or VoiceOver) |
| Keyboard (manual) | All interactive elements reachable via Tab/Enter/Escape |
| Focus management | Tested on modal open/close, page transitions, error display |

### 3.4 API Integration Tests

Test the frontend's communication with the backend API.

**Rules:**

- Mock API responses with MSW (Mock Service Worker) or equivalent
- Test all endpoints used by the frontend — both success and error responses
- Test authentication flows: login, logout, expired token, 401/403
- Test that the frontend handles unexpected API responses (500, timeout, malformed JSON)

---

## 4. Test Data Rules

- **No real patient data** in tests — use synthetic test data only
- **No real kennitala** — use clearly fake identifiers
- **No production URLs or secrets** in test fixtures
