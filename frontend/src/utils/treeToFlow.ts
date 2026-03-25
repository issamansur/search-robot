import dagre from '@dagrejs/dagre';
import type { Node, Edge } from '@xyflow/react';
import type { CrawlTreeNode } from '../types';

const NODE_W = 220;
const NODE_H = 72;

function flatten(node: CrawlTreeNode, nodes: Node[], edges: Edge[], parentId?: string) {
  const id = node.url;
  if (nodes.find((n) => n.id === id)) return; // avoid cycles

  nodes.push({
    id,
    type: 'crawlNode',
    position: { x: 0, y: 0 },
    data: { ...node },
  });

  if (parentId) {
    edges.push({
      id: `${parentId}=>${id}`,
      source: parentId,
      target: id,
      animated: !node.hasError,
      style: { stroke: node.hasError ? '#ef4444' : '#6366f1', strokeWidth: 1.5 },
    });
  }

  for (const child of node.children) {
    flatten(child, nodes, edges, id);
  }
}

export function treeToFlow(root: CrawlTreeNode): { nodes: Node[]; edges: Edge[] } {
  const nodes: Node[] = [];
  const edges: Edge[] = [];
  flatten(root, nodes, edges);

  const g = new dagre.graphlib.Graph();
  g.setGraph({ rankdir: 'TB', nodesep: 60, ranksep: 80 });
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
