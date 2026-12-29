#!/bin/sh
# Runs in the backup container. Keeps 14 days of the database, and a copy of every uploaded file.
# A file that was deleted on the server is kept for 14 more days, in uploads-removed.
set -eu
umask 077
name="database-$(date -u +%Y-%m-%d-%H%M%S).dump"

pg_dump --format=custom --file="/backups/$name.part"
mv "/backups/$name.part" "/backups/$name"

# Uploaded files never change, so only the new ones are copied.
mkdir -p /backups/uploads
cp -Ru /uploads/. /backups/uploads/

mkdir -p /backups/uploads-removed
# An empty folder means that something is wrong, unless the database has no files either.
if [ -n "$(ls -A /uploads)" ] || [ "$(psql -tAc 'SELECT count(*) FROM "StoredFiles"')" = 0 ]; then
  for copy in /backups/uploads/*; do
    [ -f "$copy" ] || continue
    if [ ! -e "/uploads/${copy##*/}" ]; then
      touch "$copy"
      mv "$copy" /backups/uploads-removed/
    fi
  done
fi
find /backups/uploads-removed -type f -mtime +13 -delete

find /backups -maxdepth 1 -name 'database-*' -mtime +13 -delete
echo "Backup ready: $name"
