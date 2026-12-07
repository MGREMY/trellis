import { requirementOf } from './requirement';

/** The result of the rewrite of the calls of `hasRoles` in a template. */
export interface TemplateRewrite {
  /** The template, with the calls rewritten */
  text: string;
  /** How many calls were rewritten */
  rewritten: number;
  /** Position of the calls that were left, because their arguments could not be read */
  failed: number[];
}

/**
 * Rewrites `<member>.hasRoles(...)` into `<authorization>.isAuthorized({ roles, mode })` in a template.
 *
 * @param text - The template
 * @param member - The member of the component holding the authentication service
 * @param authorization - The member holding the authorization service, or what creates it: called once a call is rewritten
 * @returns The new template
 */
export function rewriteTemplateCalls(
  text: string,
  member: string,
  authorization: string | (() => string)
): TemplateRewrite {
  const pattern = new RegExp(`(?<![\\w$.])(this\\s*\\.\\s*)?${escape(member)}\\s*\\??\\.\\s*hasRoles\\s*\\(`, 'g');
  const failed: number[] = [];
  let rewritten = 0;
  let output = '';
  let cursor = 0;

  for (let match = pattern.exec(text); match !== null; match = pattern.exec(text)) {
    const call = readArguments(text, pattern.lastIndex);
    const requirement = call && requirementOf(call.args, innerQuote(text, match.index));

    if (!call || requirement === undefined) {
      failed.push(match.index);
      continue;
    }

    output += `${text.slice(cursor, match.index)}${match[1] ?? ''}${typeof authorization === 'string' ? authorization : authorization()}.isAuthorized(${requirement})`;
    cursor = call.end;
    pattern.lastIndex = call.end;
    rewritten++;
  }

  return { text: output + text.slice(cursor), rewritten, failed };
}

/**
 * Tells whether a template uses a member of its component.
 *
 * @param text - The template
 * @param member - The member
 * @returns `true` when the name appears as a word, which is more than it needs to be sure to keep the member
 */
export function usesMember(text: string, member: string): boolean {
  return new RegExp(`(?<![\\w$.-])${escape(member)}(?![\\w$-])`).test(text);
}

function escape(text: string): string {
  return text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

/** Reads the arguments of a call, from just after its opening parenthesis. */
function readArguments(text: string, from: number): { args: string[]; end: number } | undefined {
  const args: string[] = [];
  const closing: Record<string, string> = { '(': ')', '[': ']', '{': '}' };
  const stack: string[] = [];
  let start = from;

  for (let index = from; index < text.length; index++) {
    const char = text[index];

    if (char === "'" || char === '"' || char === '`') {
      index = endOfString(text, index);
      if (index < 0) return undefined;
    } else if (char in closing) {
      stack.push(closing[char]);
    } else if (stack.length > 0 && char === stack[stack.length - 1]) {
      stack.pop();
    } else if (stack.length === 0 && char === ',') {
      args.push(text.slice(start, index).trim());
      start = index + 1;
    } else if (stack.length === 0 && char === ')') {
      const last = text.slice(start, index).trim();
      // `f(a, )` has a trailing comma
      if (last !== '') args.push(last);

      return { args, end: index + 1 };
    } else if (char === ')' || char === ']' || char === '}') {
      return undefined;
    }
  }

  return undefined;
}

function endOfString(text: string, start: number): number {
  for (let index = start + 1; index < text.length; index++) {
    if (text[index] === '\\') index++;
    else if (text[index] === text[start]) return index;
  }

  return -1;
}

/** The quote to write a string with, which is not the one of the attribute holding the expression. */
function innerQuote(text: string, position: number): string {
  const tagStart = text.lastIndexOf('<', position);
  if (tagStart < 0 || text.lastIndexOf('>', position) > tagStart) return "'";

  let attribute: string | undefined;
  const opening = /=\s*(["'])/g;
  const tag = text.slice(tagStart, position);

  for (let match = opening.exec(tag); match !== null; match = opening.exec(tag)) {
    const end = tag.indexOf(match[1], opening.lastIndex);

    if (end < 0) attribute = match[1];
    else opening.lastIndex = end + 1;
  }

  return attribute === "'" ? '"' : "'";
}
