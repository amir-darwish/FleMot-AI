import { Plan } from '../types/plan';
import { UserLimits } from './user-limits';
import { UserUsage } from './user-usage';

// GET /api/v1/me in docs/api-v1.md.
export interface UserProfile {
  id: string;
  plan: Plan;
  learningLanguage: string;
  translationLanguage: string;
  limits: UserLimits;
  usage: UserUsage;
  createdAt: string;
}
