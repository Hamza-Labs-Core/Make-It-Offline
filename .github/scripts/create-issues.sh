#!/bin/bash

# Script to create GitHub issues from implementation issue templates
# Usage: ./create-issues.sh [--dry-run]

set -e

REPO="meywd/Make-It-Offline"
ISSUES_DIR=".github/implementation-issues"
DRY_RUN=false

# Check if --dry-run flag is provided
if [[ "$1" == "--dry-run" ]]; then
    DRY_RUN=true
    echo "Running in DRY RUN mode - no issues will be created"
    echo ""
fi

# Check if gh CLI is installed
if ! command -v gh &> /dev/null; then
    echo "Error: GitHub CLI (gh) is not installed"
    echo "Install it from: https://cli.github.com/"
    exit 1
fi

# Check if authenticated
if ! gh auth status &> /dev/null; then
    echo "Error: Not authenticated with GitHub CLI"
    echo "Run: gh auth login"
    exit 1
fi

# Function to extract title from markdown file
extract_title() {
    local file=$1
    grep -m 1 "^# " "$file" | sed 's/^# //'
}

# Function to extract phase from markdown file
extract_phase() {
    local file=$1
    grep "^\*\*Phase:\*\*" "$file" | sed 's/\*\*Phase:\*\* //' | sed 's/ -.*//'
}

# Function to extract milestone from markdown file
extract_milestone() {
    local file=$1
    grep "^\*\*Milestone:\*\*" "$file" | sed 's/\*\*Milestone:\*\* //' | sed 's/ -.*//'
}

# Function to extract labels from filename and content
extract_labels() {
    local file=$1
    local filename=$(basename "$file" .md)
    local phase=$(extract_phase "$file" | tr ' ' '-' | tr '[:upper:]' '[:lower:]')
    local milestone=$(extract_milestone "$file" | sed 's/\([0-9]\+\)\.\([0-9]\+\).*/milestone-\1.\2/')
    
    # Extract category from filename (last part after last dash)
    local category=$(echo "$filename" | sed 's/.*-//')
    
    echo "phase-1,${milestone},${category}"
}

# Function to create issue
create_issue() {
    local file=$1
    local title=$(extract_title "$file")
    local labels=$(extract_labels "$file")
    
    echo "Creating issue: $title"
    echo "  Labels: $labels"
    
    if [ "$DRY_RUN" = true ]; then
        echo "  [DRY RUN] Would create issue with content from: $file"
    else
        gh issue create \
            --repo "$REPO" \
            --title "$title" \
            --body-file "$file" \
            --label "$labels"
        echo "  ✓ Created successfully"
    fi
    echo ""
}

# Main execution
echo "========================================"
echo "GitHub Issue Creation Script"
echo "Repository: $REPO"
echo "========================================"
echo ""

# Count total issues
TOTAL_FILES=$(find "$ISSUES_DIR" -name "phase*.md" | wc -l)
echo "Found $TOTAL_FILES implementation issues to create"
echo ""

if [ "$DRY_RUN" = false ]; then
    read -p "Continue? (y/n) " -n 1 -r
    echo ""
    if [[ ! $REPLY =~ ^[Yy]$ ]]; then
        echo "Aborted."
        exit 0
    fi
    echo ""
fi

# Create issues for Phase 1
echo "Creating Phase 1 issues..."
echo "------------------------"
for file in "$ISSUES_DIR"/phase1-*.md; do
    if [ -f "$file" ]; then
        create_issue "$file"
        # Add a small delay to avoid rate limiting
        if [ "$DRY_RUN" = false ]; then
            sleep 2
        fi
    fi
done

# Create issues for Phase 2
echo "Creating Phase 2 issues..."
echo "------------------------"
for file in "$ISSUES_DIR"/phase2-*.md; do
    if [ -f "$file" ]; then
        create_issue "$file"
        if [ "$DRY_RUN" = false ]; then
            sleep 2
        fi
    fi
done

echo "========================================"
echo "Done!"
if [ "$DRY_RUN" = true ]; then
    echo "This was a dry run. Run without --dry-run to actually create issues."
else
    echo "All issues created successfully."
    echo "View them at: https://github.com/$REPO/issues"
fi
echo "========================================"
