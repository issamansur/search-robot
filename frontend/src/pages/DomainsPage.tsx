import { useState, useCallback, useRef, useEffect, createContext, useContext } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  MiniMap,
  useNodesState,
  useEdgesState,
  useReactFlow,
  type Node,
  type Edge,
} from '@xyflow/react';
import { DomainNode } from '../components/DomainNode';
import { fetchDomains } from '../api';
import { domainTreeToFlow } from '../utils/domainTreeToFlow';
import type { DomainInfo, Stats } from '../types';

const nodeTypes = { domainNode: DomainNode };

// ── Context ──────────────────────────────────────────────────────

interface DomainsCtx {
  nodes: Node[];
  edges: Edge[];
  onNodesChange: ReturnType<typeof useNodesState>[2];
  onEdgesChange: ReturnType<typeof useEdgesState>[2];
  maxDepth: number;
  setMaxDepth: (v: number) => void;
  topN: number | undefined;
  setTopN: (v: number | undefined) => void;
  pollSec: number;
  setPollSec: (v: number) => void;
  isPolling: boolean;
  error: string;
  stats: Stats | null;
  selected: DomainInfo | null;
  setSelected: (d: DomainInfo) => void;
  start: () => void;
  stop: () => void;
}

const DomainsContext = createContext<DomainsCtx | null>(null);

const useDomains = () => {
  const ctx = useContext(DomainsContext);
  if (!ctx) throw new Error('useDomains must be used within DomainsProvider');
  return ctx;
};

// ── Provider ─────────────────────────────────────────────────────

export function DomainsProvider({ children }: { children: React.ReactNode }) {
  const [nodes, setNodes, onNodesChange] = useNodesState<Node>([]);
  const [edges, setEdges, onEdgesChange] = useEdgesState<Edge>([]);
  const { fitView } = useReactFlow();

  const [maxDepth, setMaxDepth] = useState(15);
  const [topN, setTopN] = useState<number | undefined>(3);
  const [pollSec, setPollSec] = useState(1);
  const [isPolling, setIsPolling] = useState(false);
  const [error, setError] = useState('');
  const [selected, setSelected] = useState<DomainInfo | null>(null);
  const [stats, setStats] = useState<Stats | null>(null);

  const timerRef = useRef<ReturnType<typeof setInterval> | null>(null);
  const initialFitDone = useRef(false);

  const refresh = useCallback(async () => {
    setError('');
    try {
      const domains = await fetchDomains(maxDepth, topN);
      const flow = domainTreeToFlow(domains);
      setNodes(flow.nodes);
      setEdges(flow.edges);
      setStats({ total: flow.nodes.length, errors: 0, maxDepth, lastUpdate: new Date().toLocaleTimeString() });
      if (!initialFitDone.current) {
        setTimeout(() => fitView({ padding: 0.15, duration: 400 }), 50);
        initialFitDone.current = true;
      }
    } catch (e: unknown) {
      setError(e instanceof Error ? e.message : String(e));
    }
  }, [maxDepth, topN, setNodes, setEdges, fitView]);

  const start = useCallback(() => {
    initialFitDone.current = false;
    setIsPolling(true);
    refresh();
    timerRef.current = setInterval(refresh, pollSec * 1000);
  }, [pollSec, refresh]);

  const stop = useCallback(() => {
    setIsPolling(false);
    if (timerRef.current) { clearInterval(timerRef.current); timerRef.current = null; }
  }, []);

  useEffect(() => () => { if (timerRef.current) clearInterval(timerRef.current); }, []);

  return (
    <DomainsContext.Provider value={{
      nodes, edges, onNodesChange, onEdgesChange,
      maxDepth, setMaxDepth, topN, setTopN,
      pollSec, setPollSec, isPolling, error,
      stats, selected, setSelected, start, stop,
    }}>
      {children}
    </DomainsContext.Provider>
  );
}

// ── Sidebar ───────────────────────────────────────────────────────

export function DomainsSidebar() {
  const {
    maxDepth, setMaxDepth, topN, setTopN,
    pollSec, setPollSec, isPolling, error,
    stats, selected, start, stop,
  } = useDomains();

  return (
    <>
      <div className="section section--row">
        <div>
          <label className="label">Max Depth</label>
          <input className="input input--sm" type="number" min={1} max={15} value={maxDepth}
            onChange={(e) => setMaxDepth(+e.target.value)} />
        </div>
        <div>
          <label className="label">Top N</label>
          <input className="input input--sm" type="number" min={1} placeholder="все"
            value={topN ?? ''}
            onChange={(e) => setTopN(e.target.value === '' ? undefined : +e.target.value)} />
        </div>
        <div>
          <label className="label">Polling (s)</label>
          <input className="input input--sm" type="number" min={1} max={120} value={pollSec}
            onChange={(e) => setPollSec(+e.target.value)} />
        </div>
      </div>

      <button className={`btn ${isPolling ? 'btn--stop' : 'btn--start'}`} onClick={isPolling ? stop : start}>
        {isPolling ? '⏸ Остановить' : '▶ Запустить'}
        {isPolling && <span className="pulse" />}
      </button>

      {error && <div className="error-box">{error}</div>}

      {stats && (
        <div className="section stats">
          <div className="stat"><span>Доменов</span><strong>{stats.total}</strong></div>
          <div className="stat"><span>Глубина</span><strong>{stats.maxDepth}</strong></div>
          <div className="stat"><span>Обновлено</span><strong className="val--time">{stats.lastUpdate}</strong></div>
        </div>
      )}

      {selected && (
        <div className="section node-detail">
          <div className="node-detail__header">Домен</div>
          <div className="node-detail__row"><span className="k">Домен</span><strong>{selected.domain}</strong></div>
          <div className="node-detail__row"><span className="k">Страниц</span><span>{selected.count}</span></div>
          <div className="node-detail__row"><span className="k">Внешних ссылок</span><span>{selected.external.length}</span></div>
          {selected.subdomains.length > 0 && (
            <div className="node-detail__row">
              <span className="k">Субдомены</span>
              <div className="sublist">
                {selected.subdomains.map((s) => <span key={s} className="sub-tag">{s}</span>)}
              </div>
            </div>
          )}
        </div>
      )}
    </>
  );
}

// ── Canvas ────────────────────────────────────────────────────────

export function DomainsCanvas() {
  const { nodes, edges, onNodesChange, onEdgesChange, setSelected } = useDomains();

  return (
    <>
      <ReactFlow
        nodes={nodes}
        edges={edges}
        onNodesChange={onNodesChange}
        onEdgesChange={onEdgesChange}
        nodeTypes={nodeTypes}
        defaultEdgeOptions={{ type: 'smoothstep' }}
        onNodeClick={(_, node: Node) => setSelected(node.data as unknown as DomainInfo)}
        minZoom={0.05}
        fitView
      >
        <Background color="#1e293b" gap={24} />
        <Controls />
        <MiniMap nodeColor={() => '#6366f1'} maskColor="rgba(2,6,23,0.75)" zoomable pannable />
      </ReactFlow>
      {nodes.length === 0 && (
        <div className="empty">
          <div className="empty__icon">⬡</div>
          <div className="empty__title">Граф пустой</div>
          <div className="empty__sub">Нажми «Запустить»</div>
        </div>
      )}
    </>
  );
}
