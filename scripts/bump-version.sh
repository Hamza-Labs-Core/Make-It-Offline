#!/usr/bin/env bash
# Bump version number in project files
#
# Usage:
#   ./bump-version.sh patch       # 0.1.0 -> 0.1.1
#   ./bump-version.sh minor       # 0.1.0 -> 0.2.0
#   ./bump-version.sh major       # 0.1.0 -> 1.0.0
#   ./bump-version.sh 0.2.0-beta  # Set specific version

set -e

# Colors
GREEN='\033[0;32m'
CYAN='\033[0;36m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

# Get script directory
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
ROOT_DIR="$(dirname "$SCRIPT_DIR")"

# Check arguments
if [ $# -ne 1 ]; then
    echo -e "${RED}Error: Missing version type argument${NC}"
    echo "Usage: $0 <major|minor|patch|version>"
    echo "Examples:"
    echo "  $0 patch       # Bump patch version"
    echo "  $0 minor       # Bump minor version"
    echo "  $0 major       # Bump major version"
    echo "  $0 0.2.0-beta  # Set specific version"
    exit 1
fi

VERSION_TYPE="$1"

# Find project file
PROJECT_FILE=$(find "$ROOT_DIR/src/MakeItOffline" -name "*.csproj" -type f | head -n 1)

if [ -z "$PROJECT_FILE" ]; then
    echo -e "${RED}Error: Could not find .csproj file${NC}"
    exit 1
fi

echo -e "${GREEN}Found project file: $PROJECT_FILE${NC}"

# Extract current version
if grep -q '<Version>' "$PROJECT_FILE"; then
    CURRENT_VERSION=$(grep '<Version>' "$PROJECT_FILE" | sed 's/.*<Version>\(.*\)<\/Version>.*/\1/')
    echo -e "${CYAN}Current version: $CURRENT_VERSION${NC}"
else
    echo -e "${RED}Error: Could not find version in project file${NC}"
    exit 1
fi

# Parse version components
if [[ $CURRENT_VERSION =~ ^([0-9]+)\.([0-9]+)\.([0-9]+)(-.*)?$ ]]; then
    MAJOR="${BASH_REMATCH[1]}"
    MINOR="${BASH_REMATCH[2]}"
    PATCH="${BASH_REMATCH[3]}"
    PRERELEASE="${BASH_REMATCH[4]}"
else
    echo -e "${RED}Error: Invalid version format: $CURRENT_VERSION${NC}"
    exit 1
fi

# Calculate new version
case "$VERSION_TYPE" in
    major)
        NEW_VERSION="$((MAJOR + 1)).0.0"
        ;;
    minor)
        NEW_VERSION="$MAJOR.$((MINOR + 1)).0"
        ;;
    patch)
        NEW_VERSION="$MAJOR.$MINOR.$((PATCH + 1))"
        ;;
    *)
        # Validate custom version format
        if [[ $VERSION_TYPE =~ ^[0-9]+\.[0-9]+\.[0-9]+(-.*)?$ ]]; then
            NEW_VERSION="$VERSION_TYPE"
        else
            echo -e "${RED}Error: Invalid version type or format: $VERSION_TYPE${NC}"
            echo -e "${YELLOW}Use: major, minor, patch, or a version like '0.2.0-beta'${NC}"
            exit 1
        fi
        ;;
esac

echo -e "${GREEN}New version: $NEW_VERSION${NC}"

# Ask for confirmation
read -p "Update version from $CURRENT_VERSION to $NEW_VERSION? (y/n) " -n 1 -r
echo
if [[ ! $REPLY =~ ^[Yy]$ ]]; then
    echo -e "${YELLOW}Version bump cancelled${NC}"
    exit 0
fi

# Update .csproj file
echo -e "\n${CYAN}Updating $(basename "$PROJECT_FILE")...${NC}"
sed -i.bak "s|<Version>$CURRENT_VERSION</Version>|<Version>$NEW_VERSION</Version>|g" "$PROJECT_FILE"
rm "$PROJECT_FILE.bak"

# Update VERSIONING.md
VERSIONING_FILE="$ROOT_DIR/VERSIONING.md"
if [ -f "$VERSIONING_FILE" ]; then
    echo -e "${CYAN}Updating VERSIONING.md...${NC}"
    sed -i.bak "s|Current Version\*\*: $CURRENT_VERSION|Current Version**: $NEW_VERSION|g" "$VERSIONING_FILE"
    sed -i.bak "s|\*\*Last Updated\*\*: .*|**Last Updated**: $(date +%Y-%m-%d)|g" "$VERSIONING_FILE"
    rm "$VERSIONING_FILE.bak"
fi

# Update CHANGELOG.md header if it exists
CHANGELOG_FILE="$ROOT_DIR/CHANGELOG.md"
if [ -f "$CHANGELOG_FILE" ]; then
    echo -e "${CYAN}Updating CHANGELOG.md...${NC}"

    # Check if version already exists in changelog
    if ! grep -q "\[$NEW_VERSION\]" "$CHANGELOG_FILE"; then
        # Add new version header after main header
        VERSION_HEADER="## [$NEW_VERSION] - $(date +%Y-%m-%d)"
        TEMPLATE="\n$VERSION_HEADER\n\n### Added\n\n### Changed\n\n### Fixed\n\n"

        # Insert after "# Changelog" line
        sed -i.bak "/^# Changelog$/a\\
$TEMPLATE" "$CHANGELOG_FILE"
        rm "$CHANGELOG_FILE.bak"
    fi
fi

echo -e "\n${GREEN}✅ Version bumped successfully!${NC}"
echo -e "\n${YELLOW}Next steps:${NC}"
echo -e "${NC}1. Review changes: git diff${NC}"
echo -e "${NC}2. Update CHANGELOG.md with release notes${NC}"
echo -e "${NC}3. Commit changes: git add . && git commit -m 'chore: bump version to $NEW_VERSION'${NC}"
echo -e "${NC}4. Create tag: git tag -a v$NEW_VERSION -m 'Release v$NEW_VERSION'${NC}"
echo -e "${NC}5. Push: git push origin main --tags${NC}"
