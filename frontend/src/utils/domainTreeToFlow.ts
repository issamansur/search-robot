import dagre from '@dagrejs/dagre';
import type { Node, Edge } from '@xyflow/react';
import type { DomainInfo } from '../types';

const NODE_W = 200;
const NODE_H = 76;

function flatten(node: DomainInfo, nodes: Node[], edges: Edge[], parentId?: string) {
  const id = node.domain;
  if (nodes.find((n) => n.id === id)) return;

  nodes.push({
    id,
    type: 'domainNode',
    position: { x: 0, y: 0 },
    data: { ...node },
  });

  if (parentId) {
    edges.push({
      id: `${parentId}=>${id}`,
      source: parentId,
      target: id,
      animated: true,
      style: { stroke: '#6366f1', strokeWidth: 1.5 },
    });
  }

  for (const ext of node.external) {
    flatten(ext, nodes, edges, id);
  }
}

export function domainTreeToFlow(roots: DomainInfo[]): { nodes: Node[]; edges: Edge[] } {
  const nodes: Node[] = [];
  const edges: Edge[] = [];

  for (const root of roots) {
    flatten(root, nodes, edges);
  }

  const g = new dagre.graphlib.Graph();
  g.setGraph({ rankdir: 'TB', nodesep: 70, ranksep: 90 });
  g.setDefaultEdgeLabel(() => ({}));

  for (const n of nodes) g.setNode(n.id, { width: NODE_W, height: NODE_H });
  for (const e of edges) g.setEdge(e.source, e.target);

  dagre.layout(g);

  return {
    nodes: nodes.map((n) => {
      const { x, y } = g.node(n.id);
      return { ...n, position: { x: x - NODE_W / 2, y: y - NODE_H / 2 } };
    }),
    edges,
  };
}
