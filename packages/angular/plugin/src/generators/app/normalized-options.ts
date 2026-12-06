/** Options of the application generator once their defaults are applied. */
export interface NormalizedOptions {
  name: string;
  className: string;
  propertyName: string;
  constantName: string;
  fileName: string;
  tags: string;
  prefix: string;
  skipFormat: boolean;
}
