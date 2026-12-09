export default {
  extends: ['@commitlint/config-conventional'],
  // Dependabot's bodies carry long release-note lines and links that break body-max-line-length.
  ignores: [(message) => /^Signed-off-by: dependabot\[bot\]/m.test(message)],
};
