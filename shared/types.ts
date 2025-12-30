/**
 * LLM Schedule Validator - Shared Type Definitions
 */

export type AgentType = 'claude' | 'gpt' | 'gemini' | 'grok';

export type ValidationMode = 'standard' | 'detailed';

export type IssueSeverity = 'high' | 'medium' | 'low';

export type IssueCategory = 'conflict' | 'feasibility' | 'priority' | 'other';

export interface ScheduleInput {
  text: string;
  selectedAgents: AgentType[];
  validationMode: ValidationMode;
}

export interface Issue {
  severity: IssueSeverity;
  category: IssueCategory;
  description: string;
  location?: string;
}

export interface ValidationResult {
  agent: AgentType;
  score: number;
  issues: Issue[];
  suggestions: string[];
  analysis: string;
  processingTime: number;
  success: boolean;
  error?: string;
}

export interface ValidationResponse {
  results: ValidationResult[];
  consensus?: ConsensusAnalysis;
  totalProcessingTime: number;
}

export interface ConsensusAnalysis {
  commonIssues: Issue[];
  averageScore: number;
  recommendations: string[];
}

export interface AgentConfig {
  apiKey: string;
  model?: string;
  maxTokens?: number;
  temperature?: number;
}

export interface AgentConfigs {
  claude?: AgentConfig;
  gpt?: AgentConfig;
  gemini?: AgentConfig;
  grok?: AgentConfig;
}
