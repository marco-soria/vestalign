/** Codes the Api returns as-is (VA-D-126); the SPA renders them through `core/suitability/reason-text.ts`. */
export type Axis = 'Capacity' | 'Tolerance';

/** A profile level name. Typed as string: a level the SPA does not know yet still renders (fallback text). */
export type ProfileLevel = string;
