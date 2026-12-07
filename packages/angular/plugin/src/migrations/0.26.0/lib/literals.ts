import { Expression, Node, NoSubstitutionTemplateLiteral, ObjectLiteralExpression, StringLiteral } from 'ts-morph';

/**
 * Strips the parentheses and the `satisfies` of an expression.
 *
 * @param expression - The expression
 * @returns What it evaluates
 */
export function unwrap(expression: Node | undefined): Node | undefined {
  let current = expression;

  while (current && (Node.isParenthesizedExpression(current) || Node.isSatisfiesExpression(current))) {
    current = current.getExpression();
  }

  return current;
}

/**
 * Tells whether an expression is a string without substitution.
 *
 * @param expression - The expression
 * @returns `true` for `'a'`, `"a"` and `` `a` ``
 */
export function isStringLiteral(
  expression: Node | undefined
): expression is StringLiteral | NoSubstitutionTemplateLiteral {
  return Node.isStringLiteral(expression) || Node.isNoSubstitutionTemplateLiteral(expression);
}

/**
 * Tells whether an expression is `undefined`, which an optional property treats as absent.
 *
 * @param expression - The expression
 * @returns `true` for the identifier `undefined`
 */
export function isUndefined(expression: Node | undefined): boolean {
  return Node.isIdentifier(expression) && expression.getText() === 'undefined';
}

/**
 * Reads the properties of an object literal that only has plain `key: value` and `key` entries.
 *
 * @param object - The object literal
 * @returns The value of each key, `undefined` when it has a spread, a method, a computed key or an accessor
 */
export function readProperties(object: ObjectLiteralExpression): Map<string, Expression> | undefined {
  const result = new Map<string, Expression>();

  for (const property of object.getProperties()) {
    if (Node.isShorthandPropertyAssignment(property)) {
      result.set(property.getName(), property.getNameNode());
    } else if (Node.isPropertyAssignment(property)) {
      const initializer = property.getInitializer();
      const name = property.getNameNode();

      if (!initializer || Node.isComputedPropertyName(name)) return undefined;

      result.set(Node.isStringLiteral(name) ? name.getLiteralValue() : name.getText(), initializer);
    } else {
      return undefined;
    }
  }

  return result;
}
