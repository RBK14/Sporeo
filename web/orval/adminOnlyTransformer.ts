import { defineTransformer } from 'orval'

const ADMIN_PATH_SEGMENT = '/admin/'
const COMPONENT_REF_PREFIX = '#/components/'

type Components = Record<string, Record<string, unknown> | undefined>

/**
 * Keeps only the admin endpoints (paths containing `/admin/`) and prunes every
 * component that is no longer reachable from them, so public DTOs are not generated.
 */
export const adminOnlyTransformer = defineTransformer((spec) => {
  const paths = Object.fromEntries(
    Object.entries(spec.paths ?? {}).filter(([path]) => path.includes(ADMIN_PATH_SEGMENT)),
  )
  const components = (spec.components ?? {}) as Components
  const reachable = collectReachableComponents(paths, components)

  const prunedComponents = Object.fromEntries(
    Object.entries(components).map(([section, entries]) => [
      section,
      section === 'securitySchemes' || !entries
        ? entries
        : Object.fromEntries(
            Object.entries(entries).filter(([name]) => reachable.has(`${section}/${name}`)),
          ),
    ]),
  )

  return { ...spec, paths, components: prunedComponents }
})

function collectReachableComponents(root: unknown, components: Components): Set<string> {
  const reachable = new Set<string>()
  const queue: unknown[] = [root]

  while (queue.length > 0) {
    const node = queue.pop()

    if (!node || typeof node !== 'object') {
      continue
    }

    // Object.entries also walks arrays (index → item).
    for (const [key, value] of Object.entries(node as Record<string, unknown>)) {
      if (key === '$ref' && typeof value === 'string' && value.startsWith(COMPONENT_REF_PREFIX)) {
        const componentKey = value.slice(COMPONENT_REF_PREFIX.length)

        if (!reachable.has(componentKey)) {
          reachable.add(componentKey)
          const [section, name] = componentKey.split('/')
          queue.push(components[section]?.[name])
        }
      } else {
        queue.push(value)
      }
    }
  }

  return reachable
}
