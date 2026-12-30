#!/bin/sh
set -eu
apk add --no-cache openssl >/dev/null
umask 077
if [ ! -s /private/private.pem ]; then
  openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out /private/private.pem
fi
# The worker image uses the standard non-root .NET application UID.
chown 1654:1654 /private/private.pem
chmod 400 /private/private.pem
openssl pkey -in /private/private.pem -pubout -out /public/public.pem
chmod 444 /public/public.pem
