import { logger } from '@nx/devkit';
import { Node } from 'ts-morph';

/** Something the migration could not rewrite, left untouched in the source. */
export interface Warning {
  /** Path of the file, relative to the workspace root */
  file: string;
  /** 1-based line, 0 for the file as a whole */
  line: number;
  /** What to do by hand */
  message: string;
}

/** Path of the file of a node, relative to the workspace root (the in-memory file system has a root slash). */
export function treePathOf(node: Node): string {
  return node.getSourceFile().getFilePath().replace(/^\//, '');
}

/** The constructs left untouched by a migration, listed once at its end. */
export class Warnings {
  private readonly _items = new Map<string, Warning>();

  /** Every warning, in the order they were added. */
  get items(): Warning[] {
    return [...this._items.values()];
  }

  /**
   * Records a construct left untouched.
   *
   * @param file - Path relative to the workspace root
   * @param line - 1-based line, 0 for the file as a whole
   * @param message - What to do by hand
   */
  add(file: string, line: number, message: string): void {
    this._items.set(`${file}:${line}:${message}`, { file, line, message });
  }

  /**
   * Records a construct left untouched, at a node.
   *
   * @param node - The construct
   * @param message - What to do by hand
   */
  addAt(node: Node, message: string): void {
    this.add(treePathOf(node), node.getStartLineNumber(), message);
  }

  /**
   * Logs the warnings, one line each.
   *
   * @param title - The migration, to tell where they come from
   */
  report(title: string): void {
    if (this._items.size === 0) return;

    logger.warn(`${title}: ${this._items.size} to finish by hand`);
    for (const { file, line, message } of this._items.values()) {
      logger.warn(`  ${file}${line > 0 ? `:${line}` : ''} ${message}`);
    }
  }
}
