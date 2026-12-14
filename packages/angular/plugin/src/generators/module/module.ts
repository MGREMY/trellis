import { formatTask } from '../../utils/format-task';
import { addModuleLibraries } from './lib/add-module-libraries';
import { registerModule } from './lib/register-module';
import type { NormalizedOptions } from './normalized-options';
import type { ModuleGeneratorSchema } from './schema';

import { formatFiles, joinPathFragments, names, readProjectConfiguration, type Tree } from '@nx/devkit';

/** Same rule as the ids of the back: lowercase words separated by dashes */
const ID_PATTERN = /^[a-z][a-z0-9]*(-[a-z0-9]+)*$/;

/** The id without its plural: `blogs` → `blog`, `categories` → `category`, `news` stays `news` */
function singular(id: string): string {
  if (id.endsWith('ies')) return `${id.slice(0, -3)}y`;
  if (id.endsWith('s') && !id.endsWith('ss')) return id.slice(0, -1);

  return id;
}

function normalizeOptions(tree: Tree, schema: ModuleGeneratorSchema): NormalizedOptions {
  const id = names(schema.name).fileName;
  if (!ID_PATTERN.test(id)) {
    throw new Error(`The id "${id}" is not valid: lowercase words separated by dashes, as on the back.`);
  }
  if (tree.exists(joinPathFragments('libs', 'modules', id))) {
    throw new Error(`The module "${id}" already exists in libs/modules/${id}.`);
  }

  const app = readProjectConfiguration(tree, schema.app);
  const module = names(id);
  const entity = names(schema.entity ?? singular(id));

  return {
    id,
    idClass: module.className,
    idProperty: module.propertyName,
    idConstant: module.constantName,
    idTitle: `${id.charAt(0).toUpperCase()}${id.slice(1).replace(/-/g, ' ')}`,
    entityFile: entity.fileName,
    entityClass: entity.className,
    entityProperty: entity.propertyName,
    entityConstant: entity.constantName,
    app: schema.app,
    prefix: (app as { prefix?: string }).prefix ?? 'app',
    skipFormat: schema.skipFormat ?? false,
  };
}

/**
 * Generates a module under libs/modules/<id> (model, data-access, feature), with a list, a detail page, a form, a
 * search and its translations, then declares it in an application.
 *
 * @param tree The file tree of the workspace.
 * @param schema The generator options.
 * @returns A callback that formats the workspace.
 */
export async function moduleGenerator(tree: Tree, schema: ModuleGeneratorSchema) {
  const options = normalizeOptions(tree, schema);

  await addModuleLibraries(tree, options);
  registerModule(tree, options);

  if (!options.skipFormat) {
    await formatFiles(tree);
    return formatTask(tree, ['.']);
  }

  return () => undefined;
}

export default moduleGenerator;
