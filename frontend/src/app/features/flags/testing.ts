import { FeatureFlag } from './flag.models';

export function aFlag(overrides: Partial<FeatureFlag> = {}): FeatureFlag {
  return {
    id: 'f1',
    key: 'new-checkout',
    name: 'New checkout',
    description: 'Redesigned checkout',
    environment: 'Development',
    isEnabled: true,
    rolloutPercentage: 100,
    createdAt: '2026-12-01T10:00:00Z',
    updatedAt: '2026-12-01T10:00:00Z',
    ...overrides,
  };
}
