import './HomePage.css';

type Mode = 'domains' | 'frontier' | 'storage';

interface Card {
  mode: Mode;
  icon: string;
  title: string;
  description: string;
  color: string;
  tag: string;
}

const CARDS: Card[] = [
  {
    mode: 'domains',
    icon: '🌐',
    title: 'Домены',
    description: 'Интерактивный граф обходимых доменов и связей между ними. Позволяет визуально исследовать структуру сканирования в реальном времени.',
    color: '#6366f1',
    tag: 'ReactFlow · граф',
  },
  {
    mode: 'frontier',
    icon: '⬡',
    title: 'Граница',
    description: 'Визуальный конвейер очередей сканирования: приоритизация, вежливость, статистика воркеров и сообщений по каждому этапу.',
    color: '#10b981',
    tag: 'RabbitMQ · очереди',
  },
  {
    mode: 'storage',
    icon: '📄',
    title: 'Контент',
    description: 'Просмотр сохранённых HTML-страниц из объектного хранилища. Поиск по URL и заголовку, рендер оригинального содержимого.',
    color: '#f59e0b',
    tag: 'S3 · хранилище',
  },
];

interface HomePageProps {
  onNavigate: (mode: Mode) => void;
}

export function HomePage({ onNavigate }: HomePageProps) {
  return (
    <div className="home">
      <div className="home__hero">
        <div className="home__logo">⬡</div>
        <h1 className="home__title">SearchRobot</h1>
        <p className="home__subtitle">
          Масштабируемая система поискового робота — мониторинг и визуализация
        </p>
      </div>

      <div className="home__cards">
        {CARDS.map(card => (
          <button
            key={card.mode}
            className="home-card"
            onClick={() => onNavigate(card.mode)}
            style={{ '--card-color': card.color } as React.CSSProperties}
          >
            <div className="home-card__glow" />
            <div className="home-card__icon">{card.icon}</div>
            <div className="home-card__title">{card.title}</div>
            <div className="home-card__desc">{card.description}</div>
            <div className="home-card__footer">
              <span className="home-card__tag">{card.tag}</span>
              <span className="home-card__arrow">→</span>
            </div>
          </button>
        ))}
      </div>
    </div>
  );
}
