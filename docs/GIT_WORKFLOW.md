# Git & GitHub workflow

Create the repository **under your own GitHub account** (all commits, pipelines and Azure resources must be yours).

```bash
cd EventManagementSystem
git init -b main
git add . && git commit -m "chore: initial solution scaffold"
git remote add origin https://github.com/<your-username>/event-management-system.git
git push -u origin main
git switch -c develop && git push -u origin develop
```

## Branching
- `main` - always deployable (deploys to Azure). `develop` - integration branch.
- Work on `feature/<short-name>` (e.g. `feature/waitlist-promotion`, `fix/capacity-validation`) -> PR into `develop` -> PR `develop` into `main` at milestones.
- Protect `main`: Settings -> Branches -> require PR + passing CI.

## Commits
Small, atomic, imperative, conventional prefixes: `feat:`, `fix:`, `test:`, `docs:`, `ci:`, `chore:`, `refactor:`.
Never commit secrets, `bin/obj`, `node_modules`, or `.db` files (already in `.gitignore`).

## Issues & board
Create one issue per item in `docs/CAPSTONE_CHECKLIST.md` (use the Feature template), add them to a GitHub Project board
(Todo / In progress / Done) and reference them in PRs with `Closes #n`.
