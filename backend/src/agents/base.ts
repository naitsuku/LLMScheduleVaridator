import { AgentType, ValidationResult, Issue, ValidationMode } from '../../../shared/types';

export const VALIDATION_PROMPT = `以下のスケジュールテキストを詳細に検証してください。

スケジュール:
{SCHEDULE_TEXT}

以下の観点で分析してください:
1. **時間の整合性**: 時間の重複や矛盾、非現実的な時間配分はないか
2. **実現可能性**: 移動時間、タスク切り替え時間、休憩時間は現実的か
3. **優先度と効率**: タスクの優先度は適切か、より効率的な順序はあるか
4. **リスク**: 予期せぬ問題が発生した場合の余裕はあるか

以下のJSON形式で必ず返してください（他の説明文は不要です）:
{
  "score": 0から100の評価点（整数）,
  "issues": [
    {
      "severity": "high" | "medium" | "low",
      "category": "conflict" | "feasibility" | "priority" | "other",
      "description": "問題の説明",
      "location": "該当する時間帯や項目（オプション）"
    }
  ],
  "suggestions": [
    "具体的な改善提案1",
    "具体的な改善提案2"
  ],
  "analysis": "総合的な分析と所見"
}`;

export abstract class BaseAgent {
  protected agentType: AgentType;
  protected apiKey: string;
  protected model?: string;
  protected maxTokens: number;
  protected temperature: number;

  constructor(
    agentType: AgentType,
    apiKey: string,
    options?: {
      model?: string;
      maxTokens?: number;
      temperature?: number;
    }
  ) {
    this.agentType = agentType;
    this.apiKey = apiKey;
    this.model = options?.model;
    this.maxTokens = options?.maxTokens || 2000;
    this.temperature = options?.temperature || 0.7;
  }

  abstract validate(scheduleText: string, mode: ValidationMode): Promise<ValidationResult>;

  protected createPrompt(scheduleText: string): string {
    return VALIDATION_PROMPT.replace('{SCHEDULE_TEXT}', scheduleText);
  }

  protected parseResponse(rawResponse: string): {
    score: number;
    issues: Issue[];
    suggestions: string[];
    analysis: string;
  } {
    try {
      const jsonMatch = rawResponse.match(/\{[\s\S]*\}/);
      if (!jsonMatch) {
        throw new Error('No JSON found in response');
      }

      const parsed = JSON.parse(jsonMatch[0]);

      return {
        score: parsed.score || 0,
        issues: parsed.issues || [],
        suggestions: parsed.suggestions || [],
        analysis: parsed.analysis || ''
      };
    } catch (error) {
      console.error(`[${this.agentType}] Failed to parse response:`, error);
      return {
        score: 0,
        issues: [],
        suggestions: [],
        analysis: 'レスポンスの解析に失敗しました'
      };
    }
  }

  protected createErrorResult(error: unknown): ValidationResult {
    const errorMessage = error instanceof Error ? error.message : String(error);

    return {
      agent: this.agentType,
      score: 0,
      issues: [],
      suggestions: [],
      analysis: '',
      processingTime: 0,
      success: false,
      error: errorMessage
    };
  }
}
