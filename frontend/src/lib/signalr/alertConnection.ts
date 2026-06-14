import {
  HubConnectionBuilder,
  LogLevel,
  type HubConnection,
} from "@microsoft/signalr";

const HUB_URL =
  (process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000") + "/hubs/alerts";

const IS_DEV = process.env.NODE_ENV === "development";

export function buildAlertConnection(getToken: () => string | null): HubConnection {
  return new HubConnectionBuilder()
    .withUrl(HUB_URL, {
      accessTokenFactory: () => getToken() ?? "",
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
    .configureLogging(IS_DEV ? LogLevel.Information : LogLevel.Warning)
    .build();
}
