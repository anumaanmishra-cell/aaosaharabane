import { useEffect, useState } from "react";
import { cachedGet, invalidateGet } from "../../api/client";
import type { MyKycDto } from "../../api/types";
import { kycStatus } from "../../api/types";
import { KycStages } from "../../components/KycStages";
import { Badge, Err, PageHeader } from "../../components/ui";
import { kycTone } from "../../components/pageBits";
import { useT } from "../../i18n";

const selfPaths = {
  aadhaar: "/me/aadhaar-offline",
  licence: "/me/practice-licence",
  document: "/me/kyc",
  education: "/me/kyc/education",
  experience: "/me/kyc/experience",
  fresher: "/me/kyc/fresher"
};

export function CaregiverKyc() {
  const { t } = useT();
  const [pack, setPack] = useState<MyKycDto | null>(null);
  const [error, setError] = useState("");
  async function load(fresh = false) {
    if (fresh) invalidateGet("/me/kyc");
    setPack(await cachedGet<MyKycDto>("/me/kyc"));
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  if (!pack) return <Err error={error} />;
  const subtitle = pack.agencyHandles
    ? t("agencyKyc")
    : "Complete one stage at a time. The next stage opens when the current one is done.";
  return (
    <div className="space-y-4">
      <PageHeader title={t("kyc")} subtitle={subtitle} />
      <Badge tone={kycTone(pack.status)}>
        {kycStatus[pack.status] ?? pack.status}
        {pack.status === 2 && pack.reason ? ` · ${pack.reason}` : ""}
      </Badge>
      <Err error={error} />
      <KycStages pack={pack} paths={selfPaths} onDone={() => load(true)} />
    </div>
  );
}
