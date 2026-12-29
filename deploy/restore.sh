#!/bin/sh
# Puts a backup back: ./restore.sh backups/database-2027-01-31-020000.dump
# It replaces everything that is in the database now.
set -eu
cd "$(dirname "$0")"
file="${1:?Give the backup, for example: ./restore.sh backups/database-2027-01-31-020000.dump}"
[ -f "$file" ] || { echo "There is no file $file"; exit 1; }

printf 'This replaces the whole database with %s. Type yes to continue: ' "$file"
read -r answer
[ "$answer" = yes ] || exit 1

docker compose up -d --wait postgres
docker compose exec -T postgres pg_restore --list < "$file" > /dev/null
# In case the wrong backup was chosen
docker compose run --rm --no-deps --entrypoint "sh /backup.sh" backup
docker compose stop web backend

docker compose exec -T postgres dropdb --username=assahaba --force --if-exists QuranSchool
docker compose exec -T postgres createdb --username=assahaba QuranSchool
docker compose exec -T postgres pg_restore --username=assahaba --dbname=QuranSchool --exit-on-error < "$file"

docker compose run --rm --no-deps --user root --entrypoint sh --volume "$PWD/backups/uploads:/copy:ro" backend \
  -c 'cp -Rn /copy/. /app/uploads/ && chown -R "$APP_UID" /app/uploads'
docker compose up -d --wait
echo 'The backup is back.'
