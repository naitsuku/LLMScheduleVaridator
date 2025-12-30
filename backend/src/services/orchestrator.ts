import { AgentType, ValidationResult, ValidationResponse, ConsensusAnalysis, Issue } from '../../../shared/types';
import { ClaudeAgent } from '../agents/claude';
import { GPTAgent } from '../agents/gpt';
import { GeminiAgent } from '../agents/gemini';
import { GrokAgent } from '../agents/grok';
import { BaseAgent } from '../agents/base';

export class ValidationOrchestrator {
  private agents: Map<AgentType, BaseAgent> = new Map();

  constructor() {
    this.initializeAgents();
  }

  private initializeAgents(): void {
    const claudeKey = process.env.ANTHROPIC_API_KEY;
    const gptKey = process.env.OPENAI_API_KEY;
    const geminiKey = process.env.GOOGLE_API_KEY;
    const grokKey = process.env.XAI_API_KEY;

    if (claudeKey) {
      this.agents.set('claude', new ClaudeAgent(claudeKey));
    }

    if (gptKey) {
      this.agents.set('gpt', new GPTAgent(gptKey));
    }

    if (geminiKey) {
      this.agents.set('gemini', new GeminiAgent(geminiKey));
    }

    if (grokKey) {
      this.agents.set('grok', new GrokAgent(grokKey));
    }
  }

  async validateSchedule(
    scheduleText: string,
    selectedAgents: AgentType[],
    validationMode: 'standard' | 'detailed' = 'standard'
  ): Promise<ValidationResponse> {
    const startTime = Date.now();

    const validAgents = selectedAgents.filter(agentType => this.agents.has(agentType));

    if (validAgents.length === 0) {
      throw new Error('No valid agents configured. Please check your API keys.');
    }

    const validationPromises = validAgents.map(agentType => {
      const agent = this.agents.get(agentType)!;
      return agent.validate(scheduleText, validationMode);
    });

    const results = await Promise.all(validationPromises);

    const successResults = results.filter(r => r.success);
    const consensus = successResults.length > 1 ? this.analyzeConsensus(successResults) : undefined;

    const totalProcessingTime = Date.now() - startTime;

    return {
      results,
      consensus,
      totalProcessingTime
    };
  }

  private analyzeConsensus(results: ValidationResult[]): ConsensusAnalysis {
    const allIssues = results.flatMap(r => r.issues);

    const commonIssues = this.findCommonIssues(allIssues);

    const averageScore = results.reduce((sum, r) => sum + r.score, 0) / results.length;

    const recommendations = this.generateRecommendations(results, commonIssues);

    return {
      commonIssues,
      averageScore: Math.round(averageScore),
      recommendations
    };
  }

  private findCommonIssues(allIssues: Issue[]): Issue[] {
    const issueMap = new Map<string, { issue: Issue; count: number }>();

    allIssues.forEach(issue => {
      const key = `${issue.category}-${issue.description.substring(0, 50)}`;

      if (issueMap.has(key)) {
        issueMap.get(key)!.count++;
      } else {
        issueMap.set(key, { issue, count: 1 });
      }
    });

    const threshold = Math.max(2, Math.ceil(allIssues.length / 4));

    return Array.from(issueMap.values())
      .filter(item => item.count >= threshold)
      .map(item => item.issue);
  }

  private generateRecommendations(results: ValidationResult[], commonIssues: Issue[]): string[] {
    const recommendations: string[] = [];

    if (commonIssues.length > 0) {
      recommendations.push(`複数のAIが指摘: ${commonIssues.length}件の共通課題が見つかりました`);
    }

    const highSeverityCount = commonIssues.filter(i => i.severity === 'high').length;
    if (highSeverityCount > 0) {
      recommendations.push(`重要: ${highSeverityCount}件の高優先度の問題に対処が必要です`);
    }

    const avgScore = results.reduce((sum, r) => sum + r.score, 0) / results.length;
    if (avgScore < 60) {
      recommendations.push('総合評価が低いため、スケジュールの大幅な見直しを推奨します');
    } else if (avgScore >= 80) {
      recommendations.push('全体的に良好なスケジュールです。細かい改善点のみ対応してください');
    }

    return recommendations;
  }

  getAvailableAgents(): AgentType[] {
    return Array.from(this.agents.keys());
  }
}
