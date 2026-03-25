import { memo } from 'react';
import { Handle, Position, type NodeProps } from '@xyflow/react';
import type { DomainInfo } from '../types';

export const DomainNode = memo(({ data }: NodeProps) => {
  const node = data as unknown as DomainInfo;

  return (
    <div className="dnode">
      <Handle type="target" position={Position.Top} />
      <div className="dnode__domain">{node.domain}</div>
      <div className="dnode__meta">
        <span className="dnode__pages">{node.count} стр.</span>
        {node.subdomains.length > 0 && (
          <span className="dnode__subs">{node.subdomains.length} суб.</span>
        )}
      </div>
      {node.subdomains.length > 0 && (
        <div className="dnode__sublist">
          {node.subdomains.slice(0, 3).map((s) => (
            <span key={s} className="dnode__sub">{s}</span>
          ))}
          {node.subdomains.length > 3 && (
            <span className="dnode__sub dnode__sub--more">+{node.subdomains.length - 3}</span>
          )}
        </div>
      )}
      <Handle type="source" position={Position.Bottom} />
    </div>
  );
});
