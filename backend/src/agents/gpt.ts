import OpenAI from 'openai';
import { ValidationResult, ValidationMode } from '../../../shared/types';
import { BaseAgent } from './base';

export class GPTAgent extends BaseAgent {
  private client: OpenAI;

  constructor(apiKey: string, model?: string) {
    super('gpt', apiKey, {
      model: model || 'gpt-4o',
      maxTokens: 2000,
      temperature: 0.7
    });
    this.client = new OpenAI({ apiKey });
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
      console.error('[GPT] Validation error:', error);
      return this.createErrorResult(error);
    }
  }
}
