/** A typical budget app next to this one. */
export function PrivacyPicture() {
  return (
    <svg
      className="card picture"
      viewBox="0 0 360 424"
      role="img"
      aria-label="With a typical online budget app, your transactions travel to a company’s servers. With this app, they stay on your computer, and the internet gets nothing."
    >
      <text className="quiet" x="8" y="20">
        A typical online budget app
      </text>
      <Box
        x={8}
        y={32}
        width={112}
        title="Your computer"
        text="Your bank file"
      />
      <Box
        x={240}
        y={32}
        width={112}
        title="Their servers"
        text="Your bank file"
      />
      <path className="leak" d="M120 64H232m-9-7l9 7l-9 7" />
      <text className="small" x="176" y="50">
        sent
      </text>

      <text className="left" x="8" y="140">
        This app
      </text>
      <rect className="home" x="8" y="152" width="224" height="264" rx="10" />
      <text x="120" y="176">
        Your computer
      </text>
      <Box
        x={32}
        y={188}
        width={176}
        title="Your bank file"
        text="from your bank’s website"
      />
      <path d="M120 252v12m-5-5l5 5l5-5" />
      <Box
        x={32}
        y={266}
        width={176}
        title="The app"
        text="sorts your spending"
      />
      <path d="M120 330v12m-5-5l5 5l5-5" />
      <Box
        x={32}
        y={344}
        width={176}
        title="Your answer"
        text="where your money went"
      />

      <path className="none" d="M232 298h50" />
      <path className="stop" d="M250 290l16 16m0-16l-16 16" />
      <Box x={284} y={266} width={68} title="Internet" text="nothing" />
    </svg>
  );
}

function Box({
  x,
  y,
  width,
  title,
  text,
}: {
  x: number;
  y: number;
  width: number;
  title: string;
  text: string;
}) {
  const middle = x + width / 2;

  return (
    <>
      <rect x={x} y={y} width={width} height="64" rx="8" />
      <text x={middle} y={y + 28}>
        {title}
      </text>
      <text className="small" x={middle} y={y + 47}>
        {text}
      </text>
    </>
  );
}
