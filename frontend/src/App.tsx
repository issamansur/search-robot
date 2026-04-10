import { useState, useCallback, useRef } from 'react';
import {
  ReactFlow,
  Background,
  Controls,
  MiniMap,
  useNodesState,
  useEdgesState,
  useReactFlow,
  ReactFlowProvider,
  type Node,
  type Edge,
} from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import { DomainNode } from './components/DomainNode';
import { FrontierPage } from './pages/FrontierPage';
import { StoragePageViewer } from './pages/StoragePage';
import { fetchDomains } from './api';
import { domainTreeToFlow } from './utils/domainTreeToFlow';
import type { DomainInfo, Stats } from './types';
import './App.css';

const nodeTypes = { domainNode: DomainNode };

type Mode = 'domains' | 'frontier' | 'storage';

function Graph() {
  const [nodes, setNodes, onNodesChange] = useNodesState<Node>([]);
  const [edges, setEdges, onEdgesChange] = useEdgesState<Edge>([]);
  const { fitView } = useReactFlow();

  const [mode, setMode] = useState<Mode>('domains');
  const [maxDepth, setMaxDepth] = useState(5);
  const [topN, setTopN] = useState<number | undefined>(undefined);
  const [pollSec, setPollSec] = useState(5);
  const [isPolling, setIsPolling] = useState(false);
  const [error, setError] = useState('');
  const [selectedDomain, setSelectedDomain] = useState<DomainInfo | null>(null);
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

  const switchMode = (m: Mode) => {
    stop();
    setMode(m);
    setNodes([]);
    setEdges([]);
    setStats(null);
    setSelectedDomain(null);
    setTopN(undefined);
    initialFitDone.current = false;
  };

  return (
    <div className="layout">
      <aside className="sidebar">
        <div className="logo">
          <span className="logo__icon">⬡</span>
          <span className="logo__text">SearchRobot</span>
        </div>

        <div className="tabs">
          <button className={`tab ${mode === 'domains' ? 'tab--active' : ''}`} onClick={() => switchMode('domains')}>
            Домены
          </button>
          <button className={`tab ${mode === 'frontier' ? 'tab--active' : ''}`} onClick={() => switchMode('frontier')}>
            Граница
          </button>
          <button className={`tab ${mode === 'storage' ? 'tab--active' : ''}`} onClick={() => switchMode('storage')}>
            Контент
          </button>
        </div>

        {mode === 'domains' && (
          <>
            <div className="section section--row">
              <div>
                <label className="label">Max Depth</label>
                <input className="input input--sm" type="number" min={1} max={15} value={maxDepth}
                  onChange={(e) => setMaxDepth(+e.target.value)} />
              </div>
              <div>
                <label className="label">Top N</label>
                <input
                  className="input input--sm"
                  type="number"
                  min={1}
                  placeholder="все"
                  value={topN ?? ''}
                  onChange={(e) => setTopN(e.target.value === '' ? undefined : +e.target.value)}
                />
              </div>
              <div>
                <label className="label">Интервал (с)</label>
                <input className="input input--sm" type="number" min={1} max={120} value={pollSec}
                  onChange={(e) => setPollSec(+e.target.value)} />
              </div>
            </div>

            <button className={`btn ${isPolling ? 'btn--stop' : 'btn--start'}`} onClick={isPolling ? stop : start}>
              {isPolling ? '⏸ Остановить' : '▶ Запустить'}
              {isPolling && <span className="pulse" />}
            </button>
          </>
        )}

        {error && <div className="error-box">{error}</div>}

        {mode === 'domains' && stats && (
          <div className="section stats">
            <div className="stat"><span>Доменов</span><strong>{stats.total}</strong></div>
            <div className="stat"><span>Глубина</span><strong>{stats.maxDepth}</strong></div>
            <div className="stat"><span>Обновлено</span><strong className="val--time">{stats.lastUpdate}</strong></div>
          </div>
        )}

        {mode === 'domains' && selectedDomain && (
          <div className="section node-detail">
            <div className="node-detail__header">Домен</div>
            <div className="node-detail__row"><span className="k">Домен</span><strong>{selectedDomain.domain}</strong></div>
            <div className="node-detail__row"><span className="k">Страниц</span><span>{selectedDomain.count}</span></div>
            <div className="node-detail__row"><span className="k">Внешних ссылок</span><span>{selectedDomain.external.length}</span></div>
            {selectedDomain.subdomains.length > 0 && (
              <div className="node-detail__row">
                <span className="k">Субдомены</span>
                <div className="sublist">
                  {selectedDomain.subdomains.map((s) => <span key={s} className="sub-tag">{s}</span>)}
                </div>
              </div>
            )}
          </div>
        )}
      </aside>

      <main className="canvas">
        {mode === 'frontier' && <FrontierPage />}
        {mode === 'storage' && <StoragePageViewer />}
        {mode === 'domains' && (
          <>
            <ReactFlow
              nodes={nodes}
              edges={edges}
              onNodesChange={onNodesChange}
              onEdgesChange={onEdgesChange}
              nodeTypes={nodeTypes}
              defaultEdgeOptions={{ type: 'smoothstep' }}
              onNodeClick={(_, node: Node) => setSelectedDomain(node.data as unknown as DomainInfo)}
              fitView
            >
              <Background color="#1e293b" gap={24} />
              <Controls />
              <MiniMap
                nodeColor={() => '#6366f1'}
                maskColor="rgba(2,6,23,0.75)"
                zoomable
                pannable
              />
            </ReactFlow>
            {nodes.length === 0 && (
              <div className="empty">
                <div className="empty__icon">⬡</div>
                <div className="empty__title">Граф пустой</div>
                <div className="empty__sub">Нажми «Запустить»</div>
              </div>
            )}
          </>
        )}
      </main>
    </div>
  );
}

export default function App() {
  return (
    <ReactFlowProvider>
      <Graph />
    </ReactFlowProvider>
  );
}
