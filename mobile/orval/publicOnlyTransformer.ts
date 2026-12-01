// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { defineTransformer } from 'orval'

const ADMIN_PATH_SEGMENT = '/admin/'
const COMPONENT_REF_PREFIX = '#/components/'

type Components = Record<string, Record<string, unknown> | undefined>

/**
 * Keeps only the public endpoints (paths without `/admin/`) and prunes every
 * component that is no longer reachable from them, so admin DTOs are not generated.
 * Mirror of web-admin/orval/adminOnlyTransformer.ts.
 */
export const publicOnlyTransformer = defineTransformer((spec) => {
  const paths = Object.fromEntries(
    Object.entries(spec.paths ?? {}).filter(([path]) => !path.includes(ADMIN_PATH_SEGMENT)),
  )
  const components = (spec.components ?? {}) as Components
  const reachable = collectReachableComponents(paths, components)

  const prunedComponents = Object.fromEntries(
    Object.entries(components).map(([section, entries]) => [
      section,
      section === 'securitySchemes' || !entries
        ? entries
        : Object.fromEntries(Object.entries(entries).filter(([name]) => reachable.has(`${section}/${name}`))),
    ]),
  )

  return { ...spec, paths, components: prunedComponents }
})

// JSON Pointer escaping (RFC 6901): ~1 is '/', ~0 is '~'.
function decodePointerSegment(segment: string): string {
  return segment.replaceAll('~1', '/').replaceAll('~0', '~')
}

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
        // A ref may point inside a component (…/Foo/properties/bar) – the whole component stays reachable.
        const [section, name] = value.slice(COMPONENT_REF_PREFIX.length).split('/').map(decodePointerSegment)
        const componentKey = `${section}/${name}`

        if (section && name && !reachable.has(componentKey)) {
          reachable.add(componentKey)
          queue.push(components[section]?.[name])
        }
      } else {
        queue.push(value)
      }
    }
  }

  return reachable
}
