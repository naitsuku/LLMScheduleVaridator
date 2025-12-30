import OpenAI from 'openai';
import { ValidationResult, ValidationMode } from '../../../shared/types';
import { BaseAgent } from './base';

export class GrokAgent extends BaseAgent {
  private client: OpenAI;

  constructor(apiKey: string, model?: string) {
    super('grok', apiKey, {
      model: model || 'grok-beta',
      maxTokens: 2000,
      temperature: 0.7
    });
    this.client = new OpenAI({
      apiKey,
      baseURL: 'https://api.x.ai/v1'
    });
  }

  async validate(scheduleText: string, mode: ValidationMode): Promise<ValidationResult> {
    const startTime = Date.now();

    try {
      const prompt = this.createPrompt(scheduleText);

      const response = await this.client.chat.completions.create({
        model: this.model!,
        max_tokens: this.maxTokens,
        temperature: this.temperature,
        messages: [{
          role: 'user',
          content: prompt
        }]
      });

      const rawResponse = response.choices[0]?.message?.content || '';

      const parsed = this.parseResponse(rawResponse);
      const processingTime = Date.now() - startTime;

      return {
        agent: this.agentType,
        ...parsed,
        processingTime,
        success: true
      };
    } catch (error) {
      console.error('[Grok] Validation error:', error);
      return this.createErrorResult(error);
    }
  }
}
