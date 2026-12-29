# The real server

Four programs run with Docker. Only the first one can be reached from the internet.

| Name | What it does |
|---|---|
| `web` | HTTPS, the admin website, and passes `/api` on to the backend |
| `backend` | The API for the app and the website |
| `postgres` | The database |
| `backup` | A copy of the database and the files every day |

## Start

You need a server with Docker, and a domain name that points to it. Open only the ports 22, 80 and 443 in the firewall.

```bash
cd deploy
cp .env.example .env && chmod 600 .env
nano .env                          # fill in everything
docker compose up -d --build --wait
```

Log in at `https://<domain>` as `admin`, change the password, and remove `ADMIN_PASSWORD` from `.env`.

## Update

```bash
docker compose exec backup sh /backup.sh
git pull
docker compose up -d --build --wait
```

Run `docker compose build --pull && docker compose up -d` every month too, for the security updates of the images.

## Backups

They are in `deploy/backups`: 14 days of the database, and every uploaded file. Check them with
`docker compose logs backup`. A file that was deleted on the server moves to `uploads-removed`, and is deleted there
after 14 days.

**Copy this folder to another place every day.** A copy on the same server is lost together with the server. It has
personal data of children, so the other place must be private and encrypted. Delete what is older than 14 days there
too: a student who left is erased from the server after 30 days, and must not stay in an old copy.

Put a backup back with `./restore.sh backups/<file>`. Try this before the school starts, and a few times a year.

## When something goes wrong

`docker compose logs --since 24h backend` shows the errors, and the logins that failed or were blocked. It never shows
passwords, but it has the addresses of visitors, so do not share it. Old lines are removed when the log reaches 50 MB.

## Good to know

- `docker compose down -v` deletes the database. Never use `-v` here.
- A new `JWT_SECRET_KEY` logs everyone out of the website. Phones get a new session by themselves.
- Run only one `backend`: it counts the wrong passwords in its own memory.
