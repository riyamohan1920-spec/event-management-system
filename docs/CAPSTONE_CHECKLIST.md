# Capstone checklist

Legend: **[built]** already in this scaffold - understand it, run it, extend it · **[you]** must be done by you.

## Phase 1 - Foundation
- [built] Solution + Clean Architecture layout, domain models, DbContext, JWT auth, Identity roles
- [you] Create GitHub repo under your account, push `main` + `develop` (docs/GIT_WORKFLOW.md)
- [you] Generate and commit the SQL Server `InitialCreate` migration (README)

## Phase 2 - Core features
- [built] Event CRUD + lifecycle, booking workflow, waitlist, role-based endpoints, unit tests
- [you] Add your own extras and tests (e.g. event images, ticket categories, e-mail sender, pagination, concurrency guard)

## Phase 3 - Frontend + CI
- [built] React UI for all three roles, GitHub Actions `ci.yml`, README
- [you] Open a few PRs through `develop`; confirm the CI badge is green; add screenshots to README

## Phase 4 - Cloud & polish
- [built] `deploy.yml`, Dockerfile, health endpoint, App Insights wiring
- [you] Provision Azure (docs/AZURE_DEPLOYMENT.md), set secrets, deploy, capture screenshots, rehearse the demo

## Deliverables
| Deliverable | Status |
|---|---|
| GitHub repository (history + docs) | [you] push and keep commits meaningful |
| Working application | [built] verify end-to-end locally |
| CI pipeline (build + test) | [built] `.github/workflows/ci.yml` |
| Azure deployment + screenshots | [you] |
| Architecture notes | [built] `docs/ARCHITECTURE.md` - tailor to your own decisions |
| Demo video, 5-10 min | [you] script below |

## Evaluation rubric -> where to look
| Area (weight) | Evidence |
|---|---|
| Functionality 30% | All 3 roles work; capacity + waitlist tests in `BookingServiceTests` |
| Architecture & code 25% | Layered projects, services, tests |
| GitHub practice 15% | Branches, PRs, commit messages, README, issues |
| CI/CD 15% | `ci.yml` + `deploy.yml` green runs |
| Azure 15% | Live URL, App Settings/Key Vault for secrets, `/health` |

## Demo script (5-10 min)
1. Repo tour: layers, README, Actions run, branches/PRs (1 min)
2. Register a participant -> login -> browse -> book -> fill the event -> second user lands on the waitlist (2 min)
3. Cancel the first booking -> waitlisted user promoted + notification (1 min)
4. Organiser: create draft -> publish -> attendees -> mark attendance -> attendance report (2 min)
5. Admin: dashboard + change a user's role (1 min)
6. Azure: portal resources, App Settings (no secrets in code), live `/health`, trigger a deploy (2 min)
