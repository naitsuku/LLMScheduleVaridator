import express from 'express';
import cors from 'cors';
import dotenv from 'dotenv';
import validateRouter from './routes/validate';

dotenv.config();

const app = express();
const PORT = process.env.PORT || 3001;

app.use(cors());
app.use(express.json({ limit: '10mb' }));

app.use('/api', validateRouter);

app.get('/', (req, res) => {
  res.json({
    name: 'LLM Schedule Validator API',
    version: '1.0.0',
    endpoints: {
      health: '/api/health',
      agents: '/api/agents',
      validate: 'POST /api/validate'
    }
  });
});

app.listen(PORT, () => {
  console.log(`🚀 Server running on http://localhost:${PORT}`);
  console.log(`📊 API endpoints:`);
  console.log(`   - GET  /api/health`);
  console.log(`   - GET  /api/agents`);
  console.log(`   - POST /api/validate`);
});

export default app;
