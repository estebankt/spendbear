#!/usr/bin/env bash
# Sets alreadyTested=true when the pull request behind this merge passed this same pipeline with
# exactly the same code. Whenever that isn't certain, the tests run again.
set -uo pipefail

run_tests() { echo "Running the tests: $1"; exit 0; }

case "$BUILD_REASON" in
  IndividualCI | BatchedCI) ;;
  *) run_tests "this is not a merge" ;;
esac

git rev-parse -q --verify 'HEAD^2' >/dev/null || run_tests "not a merge commit"

# The pull request contained everything on main, so what it tested is what is on main now
git merge-base --is-ancestor 'HEAD^1' 'HEAD^2' || run_tests "main had changes that the pull request did not"
git diff --quiet 'HEAD^2' HEAD || run_tests "the merge changed the code"

pull_request=$(git rev-parse 'HEAD^2')
url="${SYSTEM_COLLECTIONURI}${SYSTEM_TEAMPROJECTID}/_apis/build/builds"
url+="?definitions=${SYSTEM_DEFINITIONID}&reasonFilter=pullRequest&resultFilter=succeeded&%24top=100&api-version=7.1"
builds=$(curl -sf --max-time 20 -H "Authorization: Bearer $SYSTEM_ACCESSTOKEN" "$url") || run_tests "Azure DevOps did not answer"
passed=$(jq -r --arg sha "$pull_request" \
  '[.value[] | select(.triggerInfo["pr.sourceSha"] == $sha)][0].id // empty' <<<"$builds") || run_tests "unexpected answer"
[ -n "$passed" ] || run_tests "no successful run for $pull_request"

echo "Run $passed already tested exactly this code. Skipping the tests."
echo "##vso[task.setvariable variable=alreadyTested]true"
