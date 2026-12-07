export const ENVIRONMENTS = ['Development', 'Staging', 'Production'] as const;
export type FlagEnvironment = (typeof ENVIRONMENTS)[number];

export interface FeatureFlag {
  id: string;
  key: string;
  name: string;
  description: string | null;
  environment: FlagEnvironment;
  isEnabled: boolean;
  rolloutPercentage: number;
  createdAt: string;
  updatedAt: string;
}

export interface CreateFlagRequest {
  key: string;
  name: string;
  description: string | null;
  environment: FlagEnvironment;
  isEnabled: boolean;
  rolloutPercentage: number;
}

/** Key and environment are immutable once a flag exists. */
export type UpdateFlagRequest = Omit<CreateFlagRequest, 'key' | 'environment'>;

export interface FlagFilter {
  environment: FlagEnvironment | null;
  search: string;
}

export interface FlagEvaluation {
  key: string;
  environment: FlagEnvironment;
  subjectKey: string | null;
  enabled: boolean;
}

/** Same rules as the API's FeatureFlagValidator, for instant feedback. */
export const FLAG_RULES = {
  keyPattern: /^[a-z0-9]+(?:-[a-z0-9]+)*$/,
  keyMinLength: 3,
  keyMaxLength: 64,
  nameMaxLength: 100,
  descriptionMaxLength: 500,
} as const;
