# Contributing

## Guidelines
- Follow the .editorconfig rules for formatting and naming.
- Use small focused commits. Prefix commit messages with Conventional-style type, e.g. `feat:`, `fix:`, `chore:`.

## Branching
- Use `main` as the protected production branch.
- Create feature branches: `feature/<short-description>` or `fix/<short-description>`.

## Pull Requests
- Open PRs against `main`.
- Ensure CI (build/tests) succeed before merge.
- Provide a short description and link to any related issue.

## Commit Message Format
- Example: `feat: add Nigerian KYC service (initial impl)`

# .NET MAUI Blazor Hybrid App

## Create the project
Open a command prompt and run the following commands:

```bash
cd "C:\Users\Dr Dre\source\repos\AOOTechnologies-Enterprise\BUSINESS IDEAS\NGR-OpenBanking"

git init
git checkout -b main
git add .
git commit -m "chore: initial commit — prepare solution for FinTech_NGR_OpenBanking"

# Create repo and push (requires GitHub CLI `gh`)
gh repo create <owner>/FinTech_NGR_OpenBanking --source=. --remote=origin --push --public
# OR, if you prefer private
# gh repo create <owner>/FinTech_NGR_OpenBanking --source=. --remote=origin --push --private

# If you don't use `gh`, create repo on github.com, then:
# git remote add origin https://github.com/<owner>/FinTech_NGR_OpenBanking.git
# git push -u origin main
```