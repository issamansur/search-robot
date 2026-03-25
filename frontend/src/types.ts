export interface CrawlTreeNode {
  url: string;
  title: string | null;
  crawledAt: string;
  hasError: boolean;
  errorMessage: string | null;
  depth: number;
  children: CrawlTreeNode[];
}

export interface DomainInfo {
  domain: string;
  subdomains: string[];
  count: number;
  external: DomainInfo[];
}

export interface Stats {
  total: number;
  errors: number;
  maxDepth: number;
  lastUpdate: string;
}
