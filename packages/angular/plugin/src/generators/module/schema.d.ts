/** Options of the module generator. */
export interface ModuleGeneratorSchema {
  name: string;
  app: string;
  entity?: string;
  skipFormat?: boolean;
}
