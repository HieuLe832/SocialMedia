import "./animated-face.css";

type Expression = "idle" | "focused" | "error";
type Gaze = { x: number; y: number };

export function AnimatedFace({
  size = 80,
  expression = "idle",
  gaze = { x: 0, y: 0 },
}: {
  size?: number;
  expression?: Expression;
  gaze?: Gaze;
}) {
  const tracking = gaze.x !== 0 || gaze.y !== 0;
  const brows =
    expression === "error"
      ? "M24 24 Q30 18 36 24 M51 22 Q57 16 64 23"
      : "M24 23 Q30 19 37 22 M49 21 Q56 16 63 21";
  const mouth =
    expression === "error"
      ? "M34 64 Q43 55 53 63"
      : expression === "focused"
        ? "M37 59 Q44 65 50 59 Q45 56 37 59Z"
        : "M33 60 Q43 68 55 57";

  return (
    <svg
      className="activity-face"
      data-activity-face=""
      data-expression={expression}
      data-tracking={tracking}
      data-look-x={gaze.x}
      data-look-y={gaze.y}
      viewBox="0 0 88 88"
      width={size}
      height={size}
      aria-hidden="true"
      focusable="false"
    >
      <path
        className="face-outline"
        d="M43 5C64 4 80 17 82 37c3 22-13 41-35 45C25 86 7 71 5 48 2 25 20 7 43 5Z"
        fill="#fff"
        stroke="#242529"
        strokeWidth="2.6"
        strokeLinejoin="round"
      />
      <g
        className="face-features"
        fill="none"
        stroke="#242529"
        strokeWidth="2.3"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        <path d={brows} />
        <g className="face-eyes">
          <g
            className="face-pupils"
            style={{
              transform: `translate(${gaze.x * 3.6}px, ${gaze.y * 3.6}px)`,
            }}
          >
            <g className="face-pupil-glance" fill="#242529" stroke="none">
              <ellipse cx="31" cy="35" rx="3.7" ry="5.1" />
              <ellipse cx="56" cy="34" rx="3.8" ry="5.3" />
            </g>
          </g>
        </g>
        <path d="M44 36q-1.7 8.1-5.7 13.2 3.3 2.4 7.6.1" />
        <path d={mouth} fill={expression === "focused" ? "#242529" : "none"} />
      </g>
    </svg>
  );
}
