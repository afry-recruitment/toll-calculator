#!/bin/bash
set -e

echo "Stoppar alla containers..."
containers=$(docker ps -aq)
if [ -n "$containers" ]; then
    docker stop $containers
fi

echo "Tar bort alla containers..."
containers=$(docker ps -aq)
if [ -n "$containers" ]; then
    docker rm $containers
fi

echo "Tar bort alla images..."
images=$(docker images -aq)
if [ -n "$images" ]; then
    docker rmi -f $images
fi

echo "Tar bort alla volumes..."
volumes=$(docker volume ls -q)
if [ -n "$volumes" ]; then
    docker volume rm $volumes
fi

echo "Tar bort alla nätverk (utom standard)..."
docker network prune -f

echo "Tar bort build-cache..."
docker builder prune -a -f

echo "Slutlig städning..."
docker system prune -a --volumes -f

echo "Klart!"
