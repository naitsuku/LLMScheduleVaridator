import Anthropic from '@anthropic-ai/sdk';
import { ValidationResult, ValidationMode } from '../../../shared/types';
import { BaseAgent } from './base';

export class ClaudeAgent extends BaseAgent {
  private client: Anthropic;

  constructor(apiKey: string, model?: string) {
    super('claude', apiKey, {
      model: model || 'claude-3-5-sonnet-20241022',
      maxTokens: 2000,
      temperature: 0.7
    });
    this.client = new Anthropic({ apiKey });
  }

  async validate(scheduleText: string, mode: ValidationMode): Promise<ValidationResult> {
    const startTime = Date.now();

    try {
      const prompt = this.createPrompt(scheduleText);

      const response = await this.client.messages.create({
        model: this.model!,
        max_tokens: this.maxTokens,
        temperature: this.temperature,
        messages: [{
          role: 'user',
          content: prompt
        }]
      });

      const content = response.content[0];
      const rawResponse = content.type === 'text' ? content.text : '';

      const parsed = this.parseResponse(rawResponse);
      const processingTime = Date.now() - startTime;

      return {
        agent: this.agentType,
        ...parsed,
        processingTime,
        success: true
      };
    } catch (error) {
      console.error('[Claude] Validation error:', error);
      return this.createErrorResult(error);
    }
  }
}
