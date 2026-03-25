import { memo } from 'react';
import { Handle, Position, type NodeProps } from '@xyflow/react';
import type { CrawlTreeNode } from '../types';

function shortUrl(url: string) {
  try {
    const u = new URL(url);
    const path = u.pathname.length > 28 ? u.pathname.slice(0, 25) + '…' : u.pathname || '/';
    return { host: u.hostname, path };
  } catch {
    return { host: url, path: '' };
  }
}

export const CrawlNode = memo(({ data }: NodeProps) => {
  const node = data as unknown as CrawlTreeNode;
  const { host, path } = shortUrl(node.url);
  const time = new Date(node.crawledAt).toLocaleTimeString();

  return (
    <div className={`cnode ${node.hasError ? 'cnode--err' : ''}`}>
      <Handle type="target" position={Position.Top} />
      {node.hasError && <span className="cnode__badge">ERR</span>}
      <div className="cnode__host">{host}</div>
      <div className="cnode__path">{path}</div>
      <div className="cnode__meta">
        <span className="cnode__title">{node.title ? node.title.slice(0, 22) : ''}</span>
        <span className="cnode__time">{time}</span>
      </div>
      <Handle type="source" position={Position.Bottom} />
    </div>
  );
});
