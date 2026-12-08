import { ExplorationRole } from '../api/exploration-api';

/**
 * Labels of the risk topic codes, equal to the `RiskTopics.V1` labels of the Api (Brief #18: the Api sends codes only).
 * An unknown code (a newer Api) renders as the code itself.
 */
export const RISK_TOPIC_LABEL: Readonly<Record<string, string>> = {
  InterestRate: 'Interest rate risk',
  Credit: 'Credit risk',
  Inflation: 'Inflation risk',
  Currency: 'Currency risk',
  EmergingMarkets: 'Emerging markets risk',
  Concentration: 'Concentration risk',
  StockMarketDeclines: 'Stock market risk',
  Liquidity: 'Liquidity risk',
};

export const riskTopicLabel = (code: string) =>
  Object.hasOwn(RISK_TOPIC_LABEL, code) ? RISK_TOPIC_LABEL[code] : code;

const ROLE_BADGE: Readonly<Record<ExplorationRole, string | null>> = {
  Primary: 'Your primary pick',
  Shortlist: 'In your shortlist',
  None: null,
};

export const roleBadge = (role: ExplorationRole) => ROLE_BADGE[role] ?? null;

export const EMPTY_TEXT = 'No other eligible fund has a current prospectus analysis.';

export const excludedText = (count: number) =>
  `${count} eligible fund(s) were left out because their prospectus analysis is not current.`;

export const sourceNotCurrentText = (ticker: string) =>
  `The prospectus analysis for ${ticker} is not current, so similar funds can't be shown.`;
