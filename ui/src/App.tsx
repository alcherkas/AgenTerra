import { ChatProvider } from './context/ChatContext';
import { Layout } from './components/layout/Layout';
import { ChatWindow } from './components/chat/ChatWindow';

function App() {
  return (
    <ChatProvider>
      <Layout>
        <ChatWindow />
      </Layout>
    </ChatProvider>
  );
}

export default App;
