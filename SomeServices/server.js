// example usage:
// SERVER_ID=1 PORT=5001 node server.js
const express = require("express");
const app = express();
const port = process.env.PORT || 3000;
const serverId = process.env.SERVER_ID || "unknown";

app.get("/", (req, res) => res.send(`Hello from server ${serverId}`));

app.listen(port, () => console.log(`Server ${serverId} on ${port}`));
