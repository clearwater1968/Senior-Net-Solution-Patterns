#!/bin/sh
# Stands in for claude when run-agent.tests.cs runs run-agent.cs on Linux, as
# fake-claude.cmd does on Windows. It saves the arguments and the prompt it was
# given, prints a recorded stream, and exits with the code the test asks for.
echo "$*" > "$FAKE_CLAUDE_ARGS"
cat > "$FAKE_CLAUDE_PROMPT"
if [ -n "$FAKE_CLAUDE_STREAM" ]; then cat "$FAKE_CLAUDE_STREAM"; fi
exit "${FAKE_CLAUDE_EXIT:-0}"
