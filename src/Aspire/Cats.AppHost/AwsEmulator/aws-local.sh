#!/usr/bin/env bash
set -euo pipefail

port="${CATS_AWS_EMULATOR_PORT:-9297}"
if [[ ! "$port" =~ ^[0-9]{1,5}$ ]] || (( 10#$port < 1 || 10#$port > 65535 )); then
    echo "CATS_AWS_EMULATOR_PORT must be a port number between 1 and 65535." >&2
    exit 1
fi
port="$((10#$port))"

for arg in "$@"; do
    case "$arg" in
        --endpoint-url|--endpoint-url=*|--profile|--profile=*|--no-verify-ssl|--ca-bundle|--ca-bundle=*|--region|--region=*)
            echo "Endpoint, profile, region and TLS overrides are not allowed by aws-local.sh." >&2
            exit 1
            ;;
    esac
done

directory="$HOME/.cats/aws-emulator/$port"
for file in ca.pem config emulator_credentials; do
    if [[ ! -r "$directory/$file" ]]; then
        echo "AWS Emulator file $directory/$file is unavailable. Start the emulator first." >&2
        exit 1
    fi
done

exec env -i \
    HOME="$HOME" PATH="$PATH" \
    AWS_CONFIG_FILE="$directory/config" \
    AWS_SHARED_CREDENTIALS_FILE="$directory/emulator_credentials" \
    AWS_CA_BUNDLE="$directory/ca.pem" \
    AWS_EC2_METADATA_DISABLED=true \
    AWS_DISABLE_HOST_PREFIX_INJECTION=true \
    AWS_PAGER="" \
    NO_PROXY="*" \
    aws --endpoint-url "https://127.0.0.1:$port" --region us-east-1 "$@"
