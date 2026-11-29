// sessionLimits.ts — giới hạn của track, phiên, lời mời; phải trùng hằng số backend
// (Track.MaxPerConference, Session.MaxSpeakers, Session.Min/MaxDurationMinutes).
export const MAX_TRACKS = 5;
export const MAX_SPEAKERS_PER_SESSION = 5;
export const MIN_DURATION_MINUTES = 15;
export const MAX_DURATION_MINUTES = 240;
export const MAX_EXPECTED_SIZE = 10000;
