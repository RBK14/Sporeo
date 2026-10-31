# Sporeo – public website

Public website for Sporeo users: the landing page and the app download page. Built with the same stack as the admin
panel (`web-admin`): Vite, React, TypeScript, MUI, TanStack Router and i18next (English and Polish).

The website does not call the backend, so it needs no environment variables.

## Commands

| Command | What it does |
| --- | --- |
| `npm install` | Installs the dependencies |
| `npm run dev` | Starts the dev server on http://localhost:5174 (the admin panel uses 5173) |
| `npm run build` | Type-checks and builds the static files into `dist/` |
| `npm run preview` | Serves the built `dist/` on http://localhost:4174 |
| `npm run typecheck` | Type-checks without building |
| `npm run lint` / `npm run lint:fix` | Runs ESLint / fixes what it can |

## Brand

The icons in `public/`, the logos in `src/assets/brand/` and the theme in `src/shared/themes/` are copies of the ones
in `web-admin`. Keep them in sync by hand when the brand changes.
