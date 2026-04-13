import { useState } from 'react';
import { ReactFlowProvider } from '@xyflow/react';
import '@xyflow/react/dist/style.css';
import { DomainsProvider, DomainsSidebar, DomainsCanvas } from './pages/DomainsPage';
import { FrontierProvider, FrontierSidebar, FrontierPage } from './pages/FrontierPage';
import { StoragePageViewer } from './pages/StoragePage';
import './App.css';

type Mode = 'domains' | 'frontier' | 'storage';

function App() {
  const [mode, setMode] = useState<Mode>('domains');

  return (
    <DomainsProvider>
      <FrontierProvider>
        <div className="layout">
          <aside className="sidebar">
            <div className="logo">
              <span className="logo__icon">⬡</span>
              <span className="logo__text">SearchRobot</span>
            </div>

            <div className="tabs">
              <button className={`tab ${mode === 'domains' ? 'tab--active' : ''}`} onClick={() => setMode('domains')}>
                Домены
              </button>
              <button className={`tab ${mode === 'frontier' ? 'tab--active' : ''}`} onClick={() => setMode('frontier')}>
                Граница
              </button>
              <button className={`tab ${mode === 'storage' ? 'tab--active' : ''}`} onClick={() => setMode('storage')}>
                Контент
              </button>
            </div>

            {mode === 'domains'  && <DomainsSidebar />}
            {mode === 'frontier' && <FrontierSidebar />}
          </aside>

          <main className="canvas">
            {mode === 'domains'  && <DomainsCanvas />}
            {mode === 'frontier' && <FrontierPage />}
            {mode === 'storage'  && <StoragePageViewer />}
          </main>
        </div>
      </FrontierProvider>
    </DomainsProvider>
  );
}

export default function Root() {
  return (
    <ReactFlowProvider>
      <App />
    </ReactFlowProvider>
  );
}
