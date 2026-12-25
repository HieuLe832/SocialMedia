import type { ReactNode } from "react";

const artwork = {
  home: (
    <>
      <path
        d="M5 13 16 4l11 9v13a3 3 0 0 1-3 3H8a3 3 0 0 1-3-3Z"
        fill="#70afff"
      />
      <path d="M5 16 16 7l11 9v-4L16 3 5 12Z" fill="#2d67e9" />
      <path
        d="m2.5 14 12-10a2.4 2.4 0 0 1 3 0l12 10-2.6 3L16 8 5.1 17Z"
        fill="#3478f6"
      />
      <path d="M12 20a4 4 0 0 1 8 0v9h-8Z" fill="#2446b5" />
      <rect x="7.8" y="18" width="3" height="5" rx="1.4" fill="#e6f2ff" />
    </>
  ),
  explore: (
    <>
      <circle cx="16" cy="16" r="13.5" fill="#168e94" />
      <circle cx="16" cy="15" r="12.2" fill="#57d9cc" />
      <circle cx="16" cy="15" r="9.4" fill="#e9fcf5" />
      <path d="m23.5 7.5-4.8 10.4-10.2 5 4.6-10.6Z" fill="#254551" />
      <path d="m23.5 7.5-4.8 10.4-5.6-5.6Z" fill="#f46b56" />
      <path d="m13.1 12.3 5.6 5.6-10.2 5Z" fill="#528ae9" />
      <circle cx="16" cy="15" r="1.4" fill="#fff" />
    </>
  ),
  bell: (
    <>
      <path d="M12 26h8a4 4 0 0 1-8 0Z" fill="#bc651a" />
      <rect x="13.4" y="2" width="5.2" height="6" rx="2.6" fill="#dc871d" />
      <path
        d="M6 13a10 10 0 0 1 20 0v5c0 2 1 3.6 2.9 5v1.2c0 1-1 1.8-2 1.8H5.1c-1 0-2-.8-2-1.8V23C5 21.6 6 20 6 18Z"
        fill="#f3a52b"
      />
      <path
        d="M9 13a7 7 0 0 1 7-7c-2.8 1.5-4.1 4.8-4.1 8v6H8.2l.8-2Z"
        fill="#ffdf82"
      />
      <rect x="4" y="23" width="24" height="3" rx="1.5" fill="#df861e" />
    </>
  ),
  chat: (
    <>
      <path
        d="M17 9h5c5 0 8 3.5 8 8v1c0 3-1.5 5.4-4 6.8V29l-5.1-3H17a8 8 0 0 1 0-17Z"
        fill="#5340cb"
      />
      <path
        d="M12.5 3h4A11.5 11.5 0 0 1 28 14.5C28 21 23 25 16.5 25H12l-7 4v-7C2.5 19.8 1 17.4 1 14.5A11.5 11.5 0 0 1 12.5 3Z"
        fill="#8d75f4"
      />
      <path
        d="M5 11c1.5-3.6 5.1-5.4 9-5.4"
        fill="none"
        stroke="#c4b8ff"
        strokeWidth="2"
        strokeLinecap="round"
      />
      <g fill="#fff">
        <circle cx="8.5" cy="14.6" r="1.8" />
        <circle cx="14.5" cy="14.6" r="1.8" />
        <circle cx="20.5" cy="14.6" r="1.8" />
      </g>
    </>
  ),
  bookmark: (
    <>
      <path
        d="M7 3h17a3 3 0 0 1 3 3v22l-8.5-5-8.5 5V6a3 3 0 0 0-3-3Z"
        fill="#b64a92"
      />
      <path
        d="M5 6a3 3 0 0 1 3-3h13a3 3 0 0 1 3 3v23l-9.5-6-9.5 6Z"
        fill="#f17eb7"
      />
      <path d="M5 9V6a3 3 0 0 1 3-3h13a3 3 0 0 1 3 3v3Z" fill="#ffacd0" />
      <path
        d="m14.5 10 1.6 3.1 3.4.5-2.5 2.5.6 3.4-3.1-1.6-3.1 1.6.6-3.4-2.5-2.5 3.4-.5Z"
        fill="#fff6fb"
      />
    </>
  ),
  profile: (
    <>
      <rect x="3" y="3" width="26" height="26" rx="9" fill="#b9e9c4" />
      <circle cx="16" cy="12" r="5" fill="#21865c" />
      <path d="M7 26v-3a9 9 0 0 1 18 0v3a12 12 0 0 1-18 0Z" fill="#34b479" />
      <path
        d="M12 10a4.4 4.4 0 0 1 6.3-1.6"
        stroke="#95e1b1"
        strokeWidth="1.6"
        strokeLinecap="round"
        fill="none"
      />
    </>
  ),
  settings: (
    <>
      <path
        d="m13 2 6 0 1.2 4 3 1.7 4-1 3 5.2-2.9 3v3.4l2.9 3-3 5.2-4-1-3 1.7-1.2 4h-6l-1.2-4-3-1.7-4 1-3-5.2 2.9-3V15l-2.9-3 3-5.2 4 1 3-1.7Z"
        fill="#7c8baa"
      />
      <circle cx="16" cy="16" r="10.2" fill="#b4c3db" />
      <circle cx="16" cy="16" r="6" fill="#677590" />
      <circle cx="16" cy="16" r="3.7" fill="#f6f8fb" />
      <path
        d="M9 12a8 8 0 0 1 7-4"
        stroke="#e6edf7"
        strokeWidth="1.6"
        fill="none"
        strokeLinecap="round"
      />
    </>
  ),
  shield: (
    <>
      <path
        d="M16 2 29 7v9c0 7-6.3 11-13 14-6.7-3-13-7-13-14V7Z"
        fill="#237d61"
      />
      <path
        d="M16 5 26 9v7c0 5.4-4.9 9.1-10 11.4C10.9 25.1 6 21.4 6 16V9Z"
        fill="#4cc99a"
      />
      <path d="M16 5v22.4C10.9 25.1 6 21.4 6 16V9Z" fill="#8ce5ba" />
      <path
        d="m10.8 16 3.5 3.5 7.4-8"
        stroke="#fff"
        strokeWidth="2.7"
        fill="none"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </>
  ),
  compose: (
    <>
      <rect x="3" y="4" width="23" height="25" rx="5" fill="#e0a33d" />
      <rect x="3" y="2" width="21" height="25" rx="5" fill="#ffdc80" />
      <path
        d="M8 10h8M8 15h6M8 20h4"
        stroke="#cf8b2c"
        strokeWidth="2"
        strokeLinecap="round"
      />
      <path d="m14 20.5 1-5 10-10a3 3 0 0 1 4.2 4.2l-10 10Z" fill="#578cf4" />
      <path d="m23 7.5 4.2 4.2 2-2a3 3 0 0 0-4.2-4.2Z" fill="#ff8d9b" />
      <path d="m14 20.5 1-5 4 4Z" fill="#fff2d6" />
      <path d="m14 20.5.5-2.4 1.9 1.9Z" fill="#364d85" />
    </>
  ),
  heart: (
    <>
      <path
        d="M16 28C12 25 2 18.5 2 10.5 2 2 12 1 16 8c4-7 14-6 14 2.5C30 18.5 20 25 16 28Z"
        fill="#ee6373"
      />
      <path
        d="M16 28C21 23 26 18.5 27.5 12.5c1-4-1-6.8-3.8-8C27.8 4.8 30 7.2 30 10.5 30 18.5 20 25 16 28Z"
        fill="#d84157"
      />
      <path
        d="M6.5 10C7 7 10 6.5 12 8"
        fill="none"
        stroke="#ffc1cb"
        strokeWidth="2.5"
        strokeLinecap="round"
      />
    </>
  ),
  people: (
    <>
      <circle cx="23" cy="10" r="5.5" fill="#b089f4" />
      <path d="M15.6 25v-4.5a7.4 7.4 0 0 1 14.8 0V25Z" fill="#8f6be5" />
      <circle cx="11" cy="11.5" r="6.2" fill="#60b3fb" />
      <path d="M1.5 27v-4.1a9.5 9.5 0 0 1 19 0V27Z" fill="#3978e9" />
      <path
        d="M6 10a5 5 0 0 1 5-3"
        fill="none"
        stroke="#bce4ff"
        strokeWidth="1.7"
        strokeLinecap="round"
      />
    </>
  ),
  sparkle: (
    <>
      <path
        d="M13 2c1.5 8 4.5 11 12 13-7.5 2-10.5 5-12 13C11.5 20 8.5 17 1 15 8.5 13 11.5 10 13 2Z"
        fill="#ffbb43"
      />
      <path d="M13 2v13H1C8.5 13 11.5 10 13 2Z" fill="#ffe09a" />
      <path
        d="M25.5 1c.7 3.5 2.1 5 5.5 5.9-3.4.9-4.8 2.4-5.5 5.9C24.8 9.3 23.4 7.8 20 6.9c3.4-.9 4.8-2.4 5.5-5.9Z"
        fill="#9e81ed"
      />
      <circle cx="26" cy="25" r="2.5" fill="#55cdb4" />
    </>
  ),
  inbox: (
    <>
      <path
        d="M4 7h24l3 13v7a3 3 0 0 1-3 3H4a3 3 0 0 1-3-3v-7Z"
        fill="#4389ed"
      />
      <path d="M4 7h24l3 13H1Z" fill="#8cc5ff" />
      <rect x="8" y="2" width="16" height="18" rx="3" fill="#ecf5ff" />
      <path
        d="M12 7h8m-8 4h8"
        stroke="#8abcfa"
        strokeWidth="2"
        strokeLinecap="round"
      />
      <path
        d="M1 19h9c0 3 2.5 5 6 5s6-2 6-5h9v8a3 3 0 0 1-3 3H4a3 3 0 0 1-3-3Z"
        fill="#4b94fa"
      />
    </>
  ),
  browser: (
    <>
      <rect x="2" y="4" width="28" height="24" rx="5" fill="#3978e9" />
      <path d="M5 12h22v11a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2Z" fill="#e9f5ff" />
      <path d="M2 9a5 5 0 0 1 5-5h18a5 5 0 0 1 5 5v2H2Z" fill="#82baff" />
      <g fill="#fff">
        <circle cx="7" cy="7.5" r="1" />
        <circle cx="10.5" cy="7.5" r="1" />
        <circle cx="14" cy="7.5" r="1" />
      </g>
      <circle cx="16" cy="18.5" r="4.6" fill="#38b5df" />
      <path
        d="M12 18.5h8m-4-4.5c-2.2 2.6-2.2 6.4 0 9m0-9c2.2 2.6 2.2 6.4 0 9"
        stroke="#fff"
        strokeWidth="1"
        fill="none"
      />
    </>
  ),
  server: (
    <>
      <rect x="4" y="3" width="24" height="26" rx="5" fill="#5d50b6" />
      {[5, 13, 21].map((y) => (
        <g key={y}>
          <rect x="4" y={y} width="24" height="7" rx="2" fill="#9e90f4" />
          <path
            d={`M8 ${y + 2.5}h7`}
            stroke="#e7e3ff"
            strokeWidth="1.8"
            strokeLinecap="round"
          />
          <circle cx="23" cy={y + 3.5} r="1.7" fill="#e4ffad" />
        </g>
      ))}
    </>
  ),
  api: (
    <>
      <rect x="2" y="4" width="28" height="24" rx="7" fill="#ec7857" />
      <path d="M2 12V9a5 5 0 0 1 5-5h18a5 5 0 0 1 5 5v3Z" fill="#ffb08f" />
      <path
        d="m11 15-4 4 4 4m10-8 4 4-4 4m-3-9-4 10"
        stroke="#fff"
        strokeWidth="2.2"
        fill="none"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <circle cx="7" cy="8" r="1.3" fill="#fff4e9" />
      <circle cx="11" cy="8" r="1.3" fill="#fff4e9" />
    </>
  ),
  layers: (
    <>
      <path d="m2 21 14-7 14 7-14 9Z" fill="#5b44b9" />
      <path d="m2 16 14-7 14 7-14 9Z" fill="#8a71de" />
      <path d="m2 10 14-8 14 8-14 9Z" fill="#b899fa" />
      <path d="m2 10 14-8 14 8-14 5.5Z" fill="#d4bfff" />
      <path d="m10 10 6-3.8 6 3.8-6 3.5Z" fill="#fff" />
    </>
  ),
  adapter: (
    <>
      <rect x="3" y="3" width="26" height="26" rx="7" fill="#258a91" />
      <path d="M3 10a7 7 0 0 1 7-7h12a7 7 0 0 1 7 7v4H3Z" fill="#63d6d0" />
      <path
        d="M11 9v6m10-6v6M8 15h16v2a8 8 0 0 1-7 8v4h-2v-4a8 8 0 0 1-7-8Z"
        fill="#e8fffc"
        stroke="#e8fffc"
        strokeWidth="2"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <path
        d="M12 19h8"
        stroke="#37a4a4"
        strokeWidth="1.8"
        strokeLinecap="round"
      />
    </>
  ),
  database: (
    <>
      <path d="M4 8h24v17a12 5 0 0 1-24 0Z" fill="#2873d6" />
      <path
        d="M4 8h24v7a12 5 0 0 1-24 0Zm0 8c3 4 21 4 24 0v6a12 5 0 0 1-24 0Z"
        fill="#64aaff"
      />
      <ellipse cx="16" cy="7.5" rx="12" ry="5.5" fill="#a7d5ff" />
      <ellipse cx="16" cy="7.3" rx="7" ry="2.5" fill="#d8eeff" />
      <g fill="#e3f3ff">
        <circle cx="23" cy="15" r="1.5" />
        <circle cx="23" cy="23" r="1.5" />
      </g>
    </>
  ),
  storage: (
    <>
      <path d="M3 10 16 3l13 7v16l-13 5-13-5Z" fill="#d38839" />
      <path d="M3 10 16 15l13-5-13-7Z" fill="#ffe2a1" />
      <path d="M3 10 16 15v16L3 26Z" fill="#f1b55b" />
      <path d="m10 6.2 13 6.2v6.4l-4-1.6v-6.4L6.6 8Z" fill="#fff1cb" />
      <path d="m6 21 6 2.3v2L6 23Z" fill="#fff6de" />
    </>
  ),
  metrics: (
    <>
      <rect x="2" y="3" width="28" height="26" rx="7" fill="#e77769" />
      <path d="M5 8a3 3 0 0 1 3-3h16a3 3 0 0 1 3 3v16H5Z" fill="#fff0e8" />
      <path
        d="M7 17h4l3-8 4.2 13 3.2-7H26"
        fill="none"
        stroke="#e35f5d"
        strokeWidth="2.7"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <path
        d="M9 26h14"
        stroke="#ffc6b4"
        strokeWidth="1.6"
        strokeLinecap="round"
      />
    </>
  ),
  dashboard: (
    <>
      <rect x="2" y="3" width="28" height="25" rx="5" fill="#d89a39" />
      <rect x="5" y="9" width="22" height="16" rx="2" fill="#fff6db" />
      <rect x="2" y="3" width="28" height="7" rx="3.5" fill="#ffce72" />
      <g fill="#fff">
        <circle cx="7" cy="6.5" r="1.2" />
        <circle cx="11" cy="6.5" r="1.2" />
      </g>
      <rect x="8" y="17" width="4" height="6" rx="1" fill="#70b8ef" />
      <rect x="14" y="13" width="4" height="10" rx="1" fill="#9a81e5" />
      <rect x="20" y="11" width="4" height="12" rx="1" fill="#ee9660" />
    </>
  ),
  probe: (
    <>
      <circle cx="16" cy="16" r="14" fill="#279b86" />
      <circle cx="16" cy="16" r="11" fill="#b0edd5" />
      <circle
        cx="16"
        cy="16"
        r="7.5"
        fill="none"
        stroke="#62b9a6"
        strokeWidth="1.5"
      />
      <path d="M16 16 25 7a13 13 0 0 1 4 9Z" fill="#68c3ae" />
      <path
        d="M16 16 25 7"
        stroke="#207d70"
        strokeWidth="2"
        strokeLinecap="round"
      />
      <circle cx="16" cy="16" r="2" fill="#248573" />
      <circle cx="21.5" cy="11" r="2" fill="#fff" />
      <circle cx="11" cy="21" r="1.5" fill="#fff" />
    </>
  ),
  network: (
    <>
      <path
        d="M16 9v8M6 25v-8h20v8"
        stroke="#8a95ba"
        strokeWidth="3"
        fill="none"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <rect x="10" y="2" width="12" height="10" rx="3" fill="#8e72e6" />
      <rect x="1" y="22" width="10" height="8" rx="2.5" fill="#5ba5ee" />
      <rect x="21" y="22" width="10" height="8" rx="2.5" fill="#55bc9b" />
      <path
        d="M13 5h6M4 25h4m16 0h4"
        stroke="#fff"
        strokeWidth="1.6"
        strokeLinecap="round"
      />
    </>
  ),
  flow: (
    <>
      <path
        d="M5 7h11c6 0 6 8 0 8h-2c-8 0-8 10 0 10h9"
        stroke="#4786e2"
        strokeWidth="4"
        fill="none"
        strokeLinecap="round"
      />
      <path d="m22 18 8 7-8 7Z" fill="#3879dc" />
      <circle cx="5" cy="7" r="5" fill="#ffb964" />
      <circle cx="16" cy="15" r="4" fill="#a58bf1" />
      <circle cx="5" cy="7" r="2" fill="#fff" />
    </>
  ),
} satisfies Record<string, ReactNode>;

export type MachIconName = keyof typeof artwork;

export function MachIcon({
  name,
  size = 28,
}: {
  name: MachIconName;
  size?: number;
}) {
  return (
    <svg
      className="mach-icon"
      data-mach-icon={name}
      width={size}
      height={size}
      viewBox="0 0 32 32"
      aria-hidden="true"
      focusable="false"
    >
      {artwork[name]}
    </svg>
  );
}
