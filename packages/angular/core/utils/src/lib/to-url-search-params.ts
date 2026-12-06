type ToURLSearchParamsHandler = (params: URLSearchParams) => void;

/**
 * Builds a `URLSearchParams` by letting each handler add its parameters.
 *
 * @param handlers - Functions receiving the `URLSearchParams` to fill
 * @returns The filled `URLSearchParams`
 */
export function toURLSearchParams(...handlers: ToURLSearchParamsHandler[]): URLSearchParams {
  const urlSearchParams = new URLSearchParams();

  handlers.forEach((handler) => handler(urlSearchParams));

  return urlSearchParams;
}
