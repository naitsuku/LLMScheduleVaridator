import { Router, Request, Response } from 'express';
import { ValidationOrchestrator } from '../services/orchestrator';
import { ScheduleInput } from '../../../shared/types';

const router = Router();
const orchestrator = new ValidationOrchestrator();

router.post('/validate', async (req: Request, res: Response) => {
  try {
    const { text, selectedAgents, validationMode }: ScheduleInput = req.body;

    if (!text || !text.trim()) {
      res.status(400).json({ error: 'スケジュールテキストが必要です' });
      return;
    }

    if (!selectedAgents || selectedAgents.length === 0) {
      res.status(400).json({ error: '少なくとも1つのエージェントを選択してください' });
      return;
    }

    const result = await orchestrator.validateSchedule(
      text,
      selectedAgents,
      validationMode
    );

    res.json(result);
  } catch (error) {
    console.error('Validation error:', error);
    const errorMessage = error instanceof Error ? error.message : 'Unknown error';
    res.status(500).json({ error: errorMessage });
  }
});

router.get('/agents', (req: Request, res: Response) => {
  const availableAgents = orchestrator.getAvailableAgents();
  res.json({ agents: availableAgents });
});

router.get('/health', (req: Request, res: Response) => {
  res.json({ status: 'ok', timestamp: new Date().toISOString() });
});

export default router;
