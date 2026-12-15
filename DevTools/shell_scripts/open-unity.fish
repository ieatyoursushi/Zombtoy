#!/usr/bin/env fish
# Use the same checkout and Editor pin as the Bash launcher.
set script_dir (dirname (status filename))
exec "$script_dir/open-unity.sh"
