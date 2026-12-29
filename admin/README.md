# School administration website

The website where admins manage people, classes, subjects, lessons and news. React and TypeScript, built with Vite.
Teachers, students and parents use the mobile app.

## Run it

Start the backend first (see `../backend`), then:

```bash
npm install
npm run dev
```

Open the address it prints and log in with an admin account. Requests to `/api` go to `http://localhost:5102`.
For a backend at another address: `BACKEND_URL=http://localhost:5000 npm run dev`.

## Languages and dark mode

The website is in English and French, in light and dark. The first time it follows the browser and the device.
After that it keeps what the admin chose in that browser.

- Texts: write the English text with `t('...')` and add the French one in `src/french.ts`. The build fails without it.
- Colours: use the variables at the top of `src/styles.css`. Each one has a light and a dark value.
- Names of classes and subjects, and the news, are shown as the school typed them.

## Check it

```bash
npm test        # tests
npm run build   # types and the files for production, in dist/
```

## Put it online

Serve `dist/` and the backend from the same address, over HTTPS:

- `/api` goes to the backend.
- Every other path that is not a file returns `index.html`.

The website has no address of the backend in it, so it needs no CORS and the same files work everywhere.
