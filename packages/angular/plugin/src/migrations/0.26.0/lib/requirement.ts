/**
 * Writes the requirement of `isAuthorized` that does what a call of `hasRoles` did. Its mode is `any` when the call
 * has none, which is the default of 0.25 and not the one of 0.26.
 *
 * @param args - The arguments of the call
 * @param quote - The quote to write a string with
 * @returns The object, `undefined` when the call has not the arguments of `hasRoles`
 */
export function requirementOf(args: string[], quote = "'"): string | undefined {
  if (args.length < 1 || args.length > 2 || args.some((arg) => arg === '' || arg.startsWith('...'))) {
    return undefined;
  }

  const [roles, mode] = args;
  const entry = (key: string, value: string) => (key === value ? key : `${key}: ${value}`);

  // A single role cannot depend on the mode: the other cases (an array, a variable) can
  const modeText = mode ?? (isStringLiteral(roles) ? undefined : `${quote}any${quote}`);

  return `{ ${[entry('roles', roles), modeText === undefined ? undefined : entry('mode', modeText)]
    .filter((item) => item !== undefined)
    .join(', ')} }`;
}

function isStringLiteral(text: string): boolean {
  return /^(['"`])(?:(?!\1)[^\\]|\\.)*\1$/.test(text) && !text.includes('${');
}
