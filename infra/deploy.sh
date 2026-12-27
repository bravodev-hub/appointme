#!/usr/bin/env bash
# Creates or updates the Azure resources described in this folder. It shows the changes and asks before applying them.
# An app that already exists keeps the image it is running.
#
# Usage: infra/deploy.sh <resource-group>
set -euo pipefail

resource_group="${1:?usage: infra/deploy.sh <resource-group>}"
script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

app="$(az webapp list --resource-group "$resource_group" --query '[].name' --output tsv)"

if [[ -z "$app" ]]; then
  # The first deployment also creates the registry, so there is no image of the app yet.
  image="mcr.microsoft.com/azuredocs/aci-helloworld:latest"
else
  image="$(az webapp config show --resource-group "$resource_group" --name "$app" --query linuxFxVersion --output tsv)"
  image="${image#DOCKER|}"
fi

export INITIAL_CONTAINER_IMAGE="${image:?could not read the image of $app}"
echo "Image: $INITIAL_CONTAINER_IMAGE"

az deployment group create \
  --resource-group "$resource_group" \
  --template-file "$script_dir/main.bicep" \
  --parameters "$script_dir/main.bicepparam" \
  --confirm-with-what-if \
  --query 'properties.outputs'
